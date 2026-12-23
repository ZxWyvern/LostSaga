using System;
using System.Collections.Generic;
using LostInFolds.Combat;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>
    /// Paper-craft visual feel driver attached to Kimi's child visual Transform.
    /// Provides 12-15fps stepped cut-out animation cadence, crisp 180-degree paper flip,
    /// directional squash-and-stretch on dodge/shoot/slash/hit, recoil tilt,
    /// and drives PaperFadeDiegetic shader properties from PlayerHealth & AccessibilitySettings.
    /// Respects PauseController.IsPaused.
    /// </summary>
    public class PaperFlipAndSquashVisual : MonoBehaviour
    {
        private static readonly int FadeAmountId = Shader.PropertyToID("_FadeAmount");
        private static readonly int HitFlashAmountId = Shader.PropertyToID("_HitFlashAmount");
        private static readonly int DisableFlashId = Shader.PropertyToID("_DisableFlash");

        [Header("References")]
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private PlayerInputReader _inputReader;
        [SerializeField] private PauseController _pauseController;
        [SerializeField] private StaplePistol _staplePistol;
        [SerializeField] private RulerSlash _rulerSlash;
        [SerializeField] private PlayerHealth _playerHealth;
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private AccessibilitySettings _accessibilitySettings;

        [Header("Cut-Out Cadence (12-15 FPS Feel)")]
        [SerializeField] private bool _useSteppedCutout = true;
        [SerializeField, Range(8f, 24f)] private float _cutoutFps = 14f;

        [Header("Paper Flip")]
        [SerializeField] private float _flipSpeedDegreesPerSecond = 1080f;
        [SerializeField] private float _flipDeadzone = 0.08f;

        [Header("Walk Hop & Waddle")]
        [SerializeField] private float _walkHopFrequency = 11f;
        [SerializeField] private float _walkHopHeight = 0.13f;
        [SerializeField] private float _walkWaddleDegrees = 5.5f;

        [Header("Dodge Squash & Stretch")]
        [SerializeField] private Vector3 _dodgeScale = new Vector3(0.82f, 0.76f, 1.26f);
        [SerializeField] private float _dodgePitchDegrees = 14f;
        [SerializeField] private float _scaleRecoverSpeed = 16f;

        [Header("Shot Recoil & Slash")]
        [SerializeField] private Vector3 _shotRecoilScale = new Vector3(1.14f, 0.90f, 0.84f);
        [SerializeField] private float _recoilKickBack = 0.13f;
        [SerializeField] private float _recoilPitchDegrees = -11f;
        [SerializeField] private float _recoilRecoverSpeed = 16f;
        [SerializeField] private float _slashLeanDegrees = 20f;

        [Header("Hit Jolt & Diegetic Fade")]
        [SerializeField] private Vector3 _hitSquashScale = new Vector3(1.22f, 0.75f, 1.15f);
        [SerializeField] private float _hitRecoverSpeed = 12f;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private Renderer[] _visualRenderers;
        private MaterialPropertyBlock _propertyBlock;

        private Vector3 _baseLocalPosition;
        private Vector3 _baseLocalScale;
        private float _facingSign = 1f;
        private float _currentFlipYaw;
        private float _recoilAmount;
        private float _hitAmount;
        private float _hitFlashAmount;
        private float _dodgeReboundAmount;
        private float _diegeticFadeAmount;
        private float _stepAccumulator;
        private float _visualClock;
        private bool _wasDodging;
        private bool _wasSlashing;
        private float _slashDirSign = 1f;

        private void Awake()
        {
            _baseLocalPosition = transform.localPosition;
            _baseLocalScale = transform.localScale;
            _propertyBlock = new MaterialPropertyBlock();
            _visualRenderers = GetComponentsInChildren<Renderer>(true);

            if (_playerController == null)
            {
                _playerController = GetComponentInParent<PlayerController>();
            }

            if (_inputReader == null)
            {
                _inputReader = GetComponentInParent<PlayerInputReader>();
            }

            if (_staplePistol == null)
            {
                _staplePistol = GetComponentInParent<StaplePistol>();
            }

            if (_rulerSlash == null)
            {
                _rulerSlash = GetComponentInParent<RulerSlash>();
            }

            if (_playerHealth == null)
            {
                _playerHealth = GetComponentInParent<PlayerHealth>();
            }

            if (_pauseController == null)
            {
                _pauseController = FindFirstObjectByType<PauseController>();
            }

            if (_gameManager == null)
            {
                _gameManager = FindFirstObjectByType<GameManager>();
            }

            if (_accessibilitySettings == null && _gameManager != null)
            {
                _accessibilitySettings = _gameManager.AccessibilitySettings;
            }
        }

        private void OnEnable()
        {
            if (_staplePistol != null)
            {
                _staplePistol.OnFired += TriggerShotRecoil;
            }

            if (_playerHealth != null)
            {
                _playerHealth.OnHealthVisualChanged += HandleHealthVisualChanged;
                ApplyHealthStage(_playerHealth.CurrentStage, _playerHealth.NormalizedHealth);
            }

            SubscribeEvents();
            ApplyShaderProperties();
        }

        private void OnDisable()
        {
            if (_staplePistol != null)
            {
                _staplePistol.OnFired -= TriggerShotRecoil;
            }

            if (_playerHealth != null)
            {
                _playerHealth.OnHealthVisualChanged -= HandleHealthVisualChanged;
            }

            UnsubscribeEvents();
        }

        public void TriggerShotRecoil()
        {
            _recoilAmount = 1f;
        }

        public void TriggerHitJolt()
        {
            _hitAmount = 1f;
            _hitFlashAmount = 1f;
        }

        private void Update()
        {
            if (_pauseController != null && _pauseController.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            if (!_useSteppedCutout || _cutoutFps <= 0f)
            {
                _visualClock += dt;
                StepVisuals(dt);
                return;
            }

            float stepInterval = 1f / _cutoutFps;
            _stepAccumulator += dt;
            if (_stepAccumulator < stepInterval)
            {
                return;
            }

            // Advance in discrete cut-out frames without accumulating spiral-of-death lag.
            float steppedDt = Mathf.Min(_stepAccumulator, stepInterval * 2f);
            _stepAccumulator %= stepInterval;
            _visualClock += steppedDt;
            StepVisuals(steppedDt);
        }

        private void StepVisuals(float dt)
        {
            DecayImpulses(dt);
            float flipYaw = UpdatePaperFlip(dt);
            UpdatePositionAndTilt(dt, flipYaw);
            UpdateSquashAndStretch(dt, flipYaw);
            ApplyShaderProperties();
        }

        private void DecayImpulses(float dt)
        {
            if (_recoilAmount > 0f)
            {
                _recoilAmount = Mathf.Max(0f, _recoilAmount - _recoilRecoverSpeed * dt);
            }

            if (_hitAmount > 0f)
            {
                _hitAmount = Mathf.Max(0f, _hitAmount - _hitRecoverSpeed * dt);
            }

            if (_hitFlashAmount > 0f)
            {
                _hitFlashAmount = Mathf.Max(0f, _hitFlashAmount - (_hitRecoverSpeed * 0.85f) * dt);
            }

            if (_dodgeReboundAmount > 0f)
            {
                _dodgeReboundAmount = Mathf.Max(0f, _dodgeReboundAmount - _scaleRecoverSpeed * dt);
            }
        }

        private float UpdatePaperFlip(float dt)
        {
            float horizontalInput = 0f;
            if (_playerController != null && Mathf.Abs(_playerController.AimDirection.x) > _flipDeadzone)
            {
                horizontalInput = _playerController.AimDirection.x;
            }
            else if (_inputReader != null && Mathf.Abs(_inputReader.MoveInput.x) > _flipDeadzone)
            {
                horizontalInput = _inputReader.MoveInput.x;
            }

            if (horizontalInput > _flipDeadzone)
            {
                _facingSign = 1f;
            }
            else if (horizontalInput < -_flipDeadzone)
            {
                _facingSign = -1f;
            }

            float targetYaw = _facingSign >= 0f ? 0f : 180f;
            _currentFlipYaw = Mathf.MoveTowards(_currentFlipYaw, targetYaw, _flipSpeedDegreesPerSecond * dt);
            return _currentFlipYaw;
        }

        private void UpdatePositionAndTilt(float dt, float flipYaw)
        {
            bool isMoving = _inputReader != null && _inputReader.MoveInput.sqrMagnitude > 0.04f;
            bool isDodging = _playerController != null && _playerController.IsDodging;
            bool isSlashing = _rulerSlash != null && _rulerSlash.IsSlashing;

            if (isSlashing && !_wasSlashing)
            {
                _slashDirSign = -_slashDirSign;
            }
            _wasSlashing = isSlashing;

            float hopY = 0f;
            float waddleZ = 0f;
            if (isMoving && !isDodging)
            {
                float wave = Mathf.Sin(_visualClock * _walkHopFrequency);
                hopY = Mathf.Abs(wave) * _walkHopHeight;
                waddleZ = wave * _walkWaddleDegrees;
            }

            // Slight lift while flipping edge-on for tactile cardboard pin feel.
            float flipEdgeFactor = Mathf.Abs(Mathf.Sin(flipYaw * Mathf.Deg2Rad));
            hopY += flipEdgeFactor * 0.04f;

            float kickZ = -_recoilKickBack * _recoilAmount;
            transform.localPosition = new Vector3(
                _baseLocalPosition.x,
                _baseLocalPosition.y + hopY,
                _baseLocalPosition.z + kickZ);

            float pitchX = _recoilPitchDegrees * _recoilAmount;
            if (isDodging)
            {
                pitchX += _dodgePitchDegrees;
            }

            float slashTwistZ = isSlashing ? _slashLeanDegrees * _slashDirSign : 0f;
            float hitTiltZ = _hitAmount * -12f * _facingSign;

            transform.localRotation = Quaternion.Euler(pitchX, flipYaw, waddleZ + slashTwistZ + hitTiltZ);
        }

        private void UpdateSquashAndStretch(float dt, float flipYaw)
        {
            bool isDodging = _playerController != null && _playerController.IsDodging;
            bool isSlashing = _rulerSlash != null && _rulerSlash.IsSlashing;

            if (_wasDodging && !isDodging)
            {
                _dodgeReboundAmount = 1f;
            }
            _wasDodging = isDodging;

            Vector3 targetScale = _baseLocalScale;

            if (isDodging)
            {
                targetScale = Vector3.Scale(_baseLocalScale, _dodgeScale);
            }
            else if (isSlashing)
            {
                targetScale = Vector3.Scale(_baseLocalScale, new Vector3(1.16f, 0.92f, 1.12f));
            }
            else if (_hitAmount > 0.01f)
            {
                Vector3 hitTarget = Vector3.Scale(_baseLocalScale, _hitSquashScale);
                targetScale = Vector3.Lerp(_baseLocalScale, hitTarget, _hitAmount);
            }
            else if (_recoilAmount > 0.01f)
            {
                Vector3 recoilTarget = Vector3.Scale(_baseLocalScale, _shotRecoilScale);
                targetScale = Vector3.Lerp(_baseLocalScale, recoilTarget, _recoilAmount);
            }
            else if (_dodgeReboundAmount > 0.01f)
            {
                Vector3 reboundTarget = Vector3.Scale(_baseLocalScale, new Vector3(1.12f, 0.88f, 1.06f));
                targetScale = Vector3.Lerp(_baseLocalScale, reboundTarget, _dodgeReboundAmount);
            }

            // Subtle paper-thinning when edge-on mid-flip.
            float flipEdgeFactor = Mathf.Abs(Mathf.Sin(flipYaw * Mathf.Deg2Rad));
            targetScale.x *= Mathf.Lerp(1f, 0.78f, flipEdgeFactor);

            transform.localScale = Vector3.Lerp(transform.localScale, targetScale, Mathf.Clamp01(_scaleRecoverSpeed * dt));
        }

        private void SubscribeEvents()
        {
            UnsubscribeEvents();

            if (_gameManager == null)
            {
                _gameManager = FindFirstObjectByType<GameManager>();
            }

            if (_gameManager == null || _gameManager.EventBus == null)
            {
                return;
            }

            IEventBus bus = _gameManager.EventBus;
            _subscriptions.Add(bus.Subscribe<PlayerDamagedEvent>(HandlePlayerDamaged));
            _subscriptions.Add(bus.Subscribe<PlayerHealthVisualChangedEvent>(HandleHealthVisualEvent));
        }

        private void UnsubscribeEvents()
        {
            for (int i = 0; i < _subscriptions.Count; i++)
            {
                _subscriptions[i]?.Dispose();
            }

            _subscriptions.Clear();
        }

        private void HandlePlayerDamaged(PlayerDamagedEvent evt)
        {
            TriggerHitJolt();
        }

        private void HandleHealthVisualChanged(DiegeticHealthStage stage, float normalizedHealth)
        {
            ApplyHealthStage(stage, normalizedHealth);
        }

        private void HandleHealthVisualEvent(PlayerHealthVisualChangedEvent evt)
        {
            ApplyHealthStage((DiegeticHealthStage)evt.StageIndex, evt.NormalizedHealth);
        }

        private void ApplyHealthStage(DiegeticHealthStage stage, float normalizedHealth)
        {
            // Map 4-stage diegetic HP (SSOT Section 5) to PaperFadeDiegetic _FadeAmount:
            // Stage 0 (100-76%): 0.0, Stage 1 (75-51%): 0.30, Stage 2 (50-26%): 0.62, Stage 3 (25-1%): 0.92
            switch (stage)
            {
                case DiegeticHealthStage.Full:
                    _diegeticFadeAmount = 0f;
                    break;
                case DiegeticHealthStage.Worn:
                    _diegeticFadeAmount = 0.30f;
                    break;
                case DiegeticHealthStage.Pale:
                    _diegeticFadeAmount = 0.62f;
                    break;
                case DiegeticHealthStage.Critical:
                    _diegeticFadeAmount = 0.92f;
                    break;
                default:
                    _diegeticFadeAmount = Mathf.Clamp01(1f - normalizedHealth);
                    break;
            }
        }

        private void ApplyShaderProperties()
        {
            if (_visualRenderers == null || _visualRenderers.Length == 0)
            {
                return;
            }

            if (_propertyBlock == null)
            {
                _propertyBlock = new MaterialPropertyBlock();
            }

            if (_accessibilitySettings == null && _gameManager != null)
            {
                _accessibilitySettings = _gameManager.AccessibilitySettings;
            }

            float disableFlash = _accessibilitySettings != null && _accessibilitySettings.DisableWhiteFlash ? 1f : 0f;

            for (int i = 0; i < _visualRenderers.Length; i++)
            {
                Renderer r = _visualRenderers[i];
                if (r == null)
                {
                    continue;
                }

                r.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetFloat(FadeAmountId, _diegeticFadeAmount);
                _propertyBlock.SetFloat(HitFlashAmountId, _hitFlashAmount);
                _propertyBlock.SetFloat(DisableFlashId, disableFlash);
                r.SetPropertyBlock(_propertyBlock);
            }
        }
    }
}
