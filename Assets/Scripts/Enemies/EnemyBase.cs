using LostInFolds.Combat;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using LostInFolds.Eraser;
using UnityEngine;

namespace LostInFolds.Enemies
{
    /// <summary>
    /// Base class for Lost in Folds enemies.
    /// Manages HP, accessibility-safe hit flash (respecting DisableWhiteFlash),
    /// PaperDrop spawn, and EraserController.NotifyEnemyKilled() on death.
    /// </summary>
    public abstract class EnemyBase : MonoBehaviour, IDamageable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly Color EditorRedFlash = new Color(0.753f, 0.224f, 0.169f, 1f); // #C0392B

        [SerializeField] protected EnemyStatsConfig _statsConfig;
        [SerializeField] protected GameTuningConfig _tuningConfig;
        [SerializeField] protected AccessibilitySettings _accessibilitySettings;
        [SerializeField] protected PauseController _pauseController;
        [SerializeField] protected EraserController _eraserController;
        [SerializeField] protected GameManager _gameManager;
        [SerializeField] protected PaperDrop _paperDropPrefab;
        [SerializeField] protected Renderer[] _renderers;
        [SerializeField] private float _hitFlashDuration = 0.09f;
        [SerializeField] private float _knockbackDamping = 14f;

        [Header("Stride (root motion)")]
        [Tooltip("Steps, hops or bounds per second. Average speed stays the stats' Move Speed.")]
        [SerializeField, Min(0.1f)] private float _strideRate = 2f;
        [SerializeField, Min(0f)] private float _strideHeight = 0.15f;
        [Tooltip("Part of each stride spent on the ground.")]
        [SerializeField, Range(0.05f, 0.9f)] private float _strideGroundShare = 0.35f;
        [Tooltip("1 = moves only while in the air, 0 = constant speed.")]
        [SerializeField, Range(0f, 1f)] private float _stridePulse = 0.5f;
        [Tooltip("How much the body is pressed down on landing.")]
        [SerializeField, Range(0f, 0.5f)] private float _strideSquash = 0.12f;

        private StrideMotion _stride;
        private float _groundY;
        private float _feetBelowPivot;
        private float _restScaleY = 1f;
        private RunStateMachine _runStateMachine;
        private float _currentHealth;
        private bool _isAlive = true;
        private float _flashTimerRemaining;
        private float _staggerTimerRemaining;
        private Vector3 _knockbackVelocity;
        private MaterialPropertyBlock _propertyBlock;
        private Color[] _originalColors;

        public bool IsAlive => _isAlive;
        public bool IsStaggered => _staggerTimerRemaining > 0f;
        public float CurrentHealth => _currentHealth;
        public EnemyStatsConfig StatsConfig => _statsConfig;

        public void BindServices(
            EnemyStatsConfig statsConfig,
            AccessibilitySettings accessibilitySettings,
            PauseController pauseController,
            EraserController eraserController,
            RunStateMachine runStateMachine,
            PaperDrop paperDropPrefab = null)
        {
            if (statsConfig != null)
            {
                _statsConfig = statsConfig;
                _currentHealth = _statsConfig.MaxHealth;
            }

            if (accessibilitySettings != null) _accessibilitySettings = accessibilitySettings;
            if (pauseController != null) _pauseController = pauseController;
            if (eraserController != null) _eraserController = eraserController;
            if (runStateMachine != null) _runStateMachine = runStateMachine;
            if (paperDropPrefab != null) _paperDropPrefab = paperDropPrefab;
        }

        public void BindServices(
            EnemyStatsConfig statsConfig,
            AccessibilitySettings accessibilitySettings,
            PauseController pauseController,
            EraserController eraserController,
            GameManager gameManager,
            PaperDrop paperDropPrefab = null)
        {
            _gameManager = gameManager;
            BindServices(
                statsConfig,
                accessibilitySettings,
                pauseController,
                eraserController,
                gameManager != null ? gameManager.RunStateMachine : null,
                paperDropPrefab);
        }

        protected virtual void Awake()
        {
            _propertyBlock = new MaterialPropertyBlock();
            _currentHealth = _statsConfig != null ? _statsConfig.MaxHealth : 40f;

            if (_gameManager == null)
            {
                _gameManager = FindFirstObjectByType<GameManager>();
            }

            if (_tuningConfig == null && _gameManager != null)
            {
                _tuningConfig = _gameManager.TuningConfig;
            }

            if (_renderers == null || _renderers.Length == 0)
            {
                _renderers = GetComponentsInChildren<Renderer>();
            }

            CacheOriginalColors();
            _stride = new StrideMotion(_strideRate, _strideGroundShare, _stridePulse);
            _stride.SetPhase(Random.value * _strideGroundShare);
        }

        protected virtual void Start()
        {
            // Spawn points are at the player's pivot height, so measure where this body's own feet are.
            _groundY = FindGroundBelow();
            _restScaleY = transform.localScale.y;
            float lowest = transform.position.y;
            foreach (Renderer body in _renderers)
            {
                if (body != null)
                {
                    lowest = Mathf.Min(lowest, body.bounds.min.y);
                }
            }

            _feetBelowPivot = transform.position.y - lowest;
            StandOnGround();
        }

        private void LateUpdate()
        {
            StandOnGround();
        }

        /// <summary>Keeps the feet on the floor while the body stretches, crouches or hops.</summary>
        private void StandOnGround()
        {
            Vector3 position = transform.position;
            position.y = _groundY + _stride.Lift * _strideHeight + _feetBelowPivot * transform.localScale.y / _restScaleY;
            transform.position = position;
        }

        private float FindGroundBelow()
        {
            const float SearchDistance = 5f;
            float ground = float.NegativeInfinity;
            foreach (RaycastHit hit in Physics.RaycastAll(
                transform.position, Vector3.down, SearchDistance, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.GetComponentInParent<IDamageable>() == null)
                {
                    ground = Mathf.Max(ground, hit.point.y);
                }
            }

            return float.IsNegativeInfinity(ground) ? transform.position.y : ground;
        }

        protected bool IsMidStride => _stride.IsAirborne;

        /// <summary>Moves one frame along the ground in strides; travel, height and squash come from the same cycle.</summary>
        protected void MoveInStrides(Vector3 direction, float speed, Vector3 baseScale, float dt)
        {
            ShowStride(direction * _stride.Advance(dt, speed), baseScale);
        }

        /// <summary>Lands the current stride before standing still, so stopping never snaps the body to the ground.</summary>
        protected void FinishStride(Vector3 direction, float speed, Vector3 baseScale, float dt)
        {
            ShowStride(direction * _stride.Settle(dt, speed), baseScale);
        }

        private void ShowStride(Vector3 travel, Vector3 baseScale)
        {
            transform.position += travel;

            float squash = _stride.Squash * _strideSquash;
            transform.localScale = new Vector3(
                baseScale.x * (1f + squash * 0.5f), baseScale.y * (1f - squash), baseScale.z * (1f + squash * 0.5f));
        }

        /// <summary>Burst movement that leaves fast and slows down; covers the same distance as constant speed.</summary>
        protected static float GetBurstSpeedFactor(float progress)
        {
            const float Punch = 0.35f;
            return 1f + Punch * (1f - 2f * Mathf.Clamp01(progress));
        }

        protected virtual void Update()
        {
            if (_pauseController != null && _pauseController.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;

            if (_staggerTimerRemaining > 0f)
            {
                _staggerTimerRemaining = Mathf.Max(0f, _staggerTimerRemaining - dt);
                if (_knockbackVelocity.sqrMagnitude > 0.001f)
                {
                    transform.position += _knockbackVelocity * dt;
                    _knockbackVelocity = Vector3.Lerp(_knockbackVelocity, Vector3.zero, Mathf.Clamp01(_knockbackDamping * dt));
                }
            }

            if (_flashTimerRemaining > 0f)
            {
                _flashTimerRemaining = Mathf.Max(0f, _flashTimerRemaining - dt);
                if (_flashTimerRemaining <= 0f)
                {
                    RestoreOriginalColors();
                }
            }
        }

        public virtual void TakeDamage(float amount, Vector3 hitPoint)
        {
            if (!_isAlive || amount <= 0f)
            {
                return;
            }

            _currentHealth -= amount;
            TriggerHitFlash();

            if (_gameManager != null && _gameManager.EventBus != null)
            {
                _gameManager.EventBus.Publish(new EnemyDamagedEvent(hitPoint, amount, isReflectedOrCritical: false));
            }

            if (_currentHealth <= 0f)
            {
                Die();
            }
        }

        public virtual void ApplyStagger(Vector3 direction, float force, float stunSeconds)
        {
            if (!_isAlive)
            {
                return;
            }

            Vector3 flatDir = new Vector3(direction.x, 0f, direction.z);
            if (flatDir.sqrMagnitude > 0.0001f)
            {
                _knockbackVelocity = flatDir.normalized * Mathf.Max(0f, force);
            }

            if (stunSeconds > _staggerTimerRemaining)
            {
                _staggerTimerRemaining = stunSeconds;
            }
        }

        protected float GetTelegraphSeconds()
        {
            return _tuningConfig != null ? _tuningConfig.EnemyTelegraphSeconds : 0.35f;
        }

        protected void TriggerTelegraphTint(float durationSeconds)
        {
            ApplyTint(EditorRedFlash, durationSeconds);
        }

        protected virtual void Die()
        {
            if (!_isAlive)
            {
                return;
            }

            _isAlive = false;

            if (_eraserController != null)
            {
                _eraserController.NotifyEnemyKilled(transform.position);
            }

            if (_gameManager != null && _gameManager.EventBus != null)
            {
                string enemyName = _statsConfig != null ? _statsConfig.EnemyName : gameObject.name;
                int paperDropCount = _statsConfig != null ? _statsConfig.PaperDropCount : 1;
                _gameManager.EventBus.Publish(new EnemyKilledEvent(enemyName, transform.position, paperDropCount));
            }

            SpawnPaperDrop();
            Destroy(gameObject);
        }

        private void SpawnPaperDrop()
        {
            if (_paperDropPrefab == null)
            {
                return;
            }

            int dropCount = _statsConfig != null ? _statsConfig.PaperDropCount : 1;
            if (dropCount <= 0)
            {
                return;
            }

            PaperDrop drop = Instantiate(_paperDropPrefab, transform.position + Vector3.up * 0.4f, Quaternion.identity);
            RunStateMachine stateMachine = _runStateMachine != null
                ? _runStateMachine
                : (_gameManager != null ? _gameManager.RunStateMachine : null);
            drop.Initialize(dropCount, stateMachine, _pauseController);
        }

        private void TriggerHitFlash()
        {
            bool disableWhiteFlash = _accessibilitySettings != null && _accessibilitySettings.DisableWhiteFlash;
            Color flashColor = disableWhiteFlash ? EditorRedFlash : Color.white;
            ApplyTint(flashColor, _hitFlashDuration);
        }

        private void ApplyTint(Color tintColor, float durationSeconds)
        {
            if (_renderers == null || _renderers.Length == 0)
            {
                return;
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null)
                {
                    continue;
                }

                r.GetPropertyBlock(_propertyBlock);
                _propertyBlock.SetColor(BaseColorId, tintColor);
                _propertyBlock.SetColor(ColorId, tintColor);
                r.SetPropertyBlock(_propertyBlock);
            }

            _flashTimerRemaining = durationSeconds;
        }

        private void CacheOriginalColors()
        {
            if (_renderers == null)
            {
                _originalColors = System.Array.Empty<Color>();
                return;
            }

            _originalColors = new Color[_renderers.Length];
            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null || r.sharedMaterial == null)
                {
                    _originalColors[i] = Color.white;
                    continue;
                }

                Material mat = r.sharedMaterial;
                if (mat.HasProperty(BaseColorId))
                {
                    _originalColors[i] = mat.GetColor(BaseColorId);
                }
                else if (mat.HasProperty(ColorId))
                {
                    _originalColors[i] = mat.GetColor(ColorId);
                }
                else
                {
                    _originalColors[i] = Color.white;
                }
            }
        }

        private void RestoreOriginalColors()
        {
            if (_renderers == null)
            {
                return;
            }

            for (int i = 0; i < _renderers.Length; i++)
            {
                Renderer r = _renderers[i];
                if (r == null)
                {
                    continue;
                }

                r.GetPropertyBlock(_propertyBlock);
                Color original = i < _originalColors.Length ? _originalColors[i] : Color.white;
                _propertyBlock.SetColor(BaseColorId, original);
                _propertyBlock.SetColor(ColorId, original);
                r.SetPropertyBlock(_propertyBlock);
            }
        }
    }
}
