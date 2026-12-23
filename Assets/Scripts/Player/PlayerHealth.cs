using System;
using LostInFolds.Combat;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using LostInFolds.Village;
using UnityEngine;

namespace LostInFolds.Player
{
    /// <summary>
    /// MonoBehaviour adapter wrapping DiegeticHealthModel.
    /// Respects PlayerController i-frames and PauseController.
    /// Fires diegetic visual stage events (no numeric HP bar / HUD numbers).
    /// </summary>
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private GameTuningConfig _tuningConfig;
        [SerializeField] private PauseController _pauseController;
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private VillageManager _villageManager;
        [SerializeField] private GameManager _gameManager;

        private DiegeticHealthModel _model;

        public DiegeticHealthModel Model => _model;
        public bool IsAlive => _model != null && _model.IsAlive;
        public float CurrentHealth => _model != null ? _model.CurrentHealth : 0f;
        public float MaxHealth => _model != null ? _model.MaxHealth : 0f;
        public float NormalizedHealth => _model != null ? _model.NormalizedHealth : 0f;
        public DiegeticHealthStage CurrentStage => _model != null ? _model.CurrentStage : DiegeticHealthStage.Full;

        public event Action<DiegeticHealthStage, float> OnHealthVisualChanged;
        public event Action OnDied;

        private void Awake()
        {
            if (_playerController == null)
            {
                _playerController = GetComponent<PlayerController>();
            }

            if (_gameManager == null)
            {
                _gameManager = FindFirstObjectByType<GameManager>();
            }

            InitializeModel();
        }

        private void OnEnable()
        {
            if (_model != null)
            {
                _model.OnVisualStateChanged += HandleVisualStateChanged;
                _model.OnDied += HandleDied;
            }
        }

        private void OnDisable()
        {
            if (_model != null)
            {
                _model.OnVisualStateChanged -= HandleVisualStateChanged;
                _model.OnDied -= HandleDied;
            }
        }

        private void Start()
        {
            ApplyUpgradesAndReset();
        }

        private void Update()
        {
            if (_model == null)
            {
                return;
            }

            if (_pauseController != null && _pauseController.IsPaused)
            {
                return;
            }

            _model.Tick(Time.deltaTime);
        }

        public void InitializeModel()
        {
            float baseMaxHealth = _tuningConfig != null ? _tuningConfig.MaxHealth : 100f;
            float regenDelay = _tuningConfig != null ? _tuningConfig.RegenDelay : 4f;
            float regenDuration = _tuningConfig != null ? _tuningConfig.RegenDuration : 6f;

            if (_model == null)
            {
                _model = new DiegeticHealthModel(baseMaxHealth, regenDelay, regenDuration);
                if (isActiveAndEnabled)
                {
                    _model.OnVisualStateChanged += HandleVisualStateChanged;
                    _model.OnDied += HandleDied;
                }
            }
            else
            {
                _model.Configure(baseMaxHealth, regenDelay, regenDuration, resetCurrentHealth: true);
            }
        }

        public void ApplyUpgradesAndReset()
        {
            if (_model == null)
            {
                InitializeModel();
            }

            float baseMaxHealth = _tuningConfig != null ? _tuningConfig.MaxHealth : 100f;
            float bonusHealth = _villageManager != null ? _villageManager.GetMaxHealthBonus() : 0f;
            float regenDelay = _tuningConfig != null ? _tuningConfig.RegenDelay : 4f;
            float regenDuration = _tuningConfig != null ? _tuningConfig.RegenDuration : 6f;

            _model.Configure(baseMaxHealth + bonusHealth, regenDelay, regenDuration, resetCurrentHealth: true);
            OnHealthVisualChanged?.Invoke(_model.CurrentStage, _model.NormalizedHealth);
            PublishEvent(new PlayerHealthVisualChangedEvent((int)_model.CurrentStage, _model.NormalizedHealth));
        }

        public void TakeDamage(float amount, Vector3 hitPoint)
        {
            if (_model == null || !_model.IsAlive || amount <= 0f)
            {
                return;
            }

            if (_pauseController != null && _pauseController.IsPaused)
            {
                return;
            }

            if (_playerController != null && _playerController.IsInvulnerable)
            {
                return;
            }

            float previousHealth = _model.CurrentHealth;
            _model.Damage(amount);

            float appliedDamage = previousHealth - _model.CurrentHealth;
            if (appliedDamage > 0f)
            {
                PublishEvent(new PlayerDamagedEvent(appliedDamage, hitPoint));
            }
        }

        public void ResetHealth()
        {
            if (_model == null)
            {
                InitializeModel();
                return;
            }

            _model.ResetHealth();
        }

        private void HandleVisualStateChanged(DiegeticHealthStage stage, float normalizedHealth)
        {
            OnHealthVisualChanged?.Invoke(stage, normalizedHealth);
            PublishEvent(new PlayerHealthVisualChangedEvent((int)stage, normalizedHealth));
        }

        private void HandleDied()
        {
            OnDied?.Invoke();
            PublishEvent(new PlayerDiedEvent());
        }

        private void PublishEvent<T>(T evt) where T : struct, IGameEvent
        {
            if (_gameManager != null && _gameManager.EventBus != null)
            {
                _gameManager.EventBus.Publish(evt);
            }
        }
    }
}
