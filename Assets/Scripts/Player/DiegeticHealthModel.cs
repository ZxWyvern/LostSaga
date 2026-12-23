using System;

namespace LostInFolds.Player
{
    /// <summary>
    /// Four diegetic health stages mapped directly from SSOT:
    /// Full (76-100%), Worn (51-75%), Pale (26-50%), Critical (1-25%).
    /// </summary>
    public enum DiegeticHealthStage
    {
        Full = 0,
        Worn = 1,
        Pale = 2,
        Critical = 3
    }

    /// <summary>
    /// Pure C# domain model for Kimi's internal HP, diegetic fade stage, and delayed regeneration.
    /// Free of MonoBehaviour dependencies so it can be unit-tested in EditMode.
    /// </summary>
    public sealed class DiegeticHealthModel
    {
        private const float FullThreshold = 0.75f;
        private const float WornThreshold = 0.50f;
        private const float PaleThreshold = 0.25f;

        private float _maxHealth;
        private float _currentHealth;
        private float _regenDelay;
        private float _regenDuration;
        private float _timeSinceLastDamage;
        private DiegeticHealthStage _currentStage;

        public float CurrentHealth => _currentHealth;
        public float MaxHealth => _maxHealth;
        public float NormalizedHealth => _maxHealth > 0f ? _currentHealth / _maxHealth : 0f;
        public bool IsAlive => _currentHealth > 0f;
        public DiegeticHealthStage CurrentStage => _currentStage;
        public float TimeSinceLastDamage => _timeSinceLastDamage;

        public event Action<DiegeticHealthStage, float> OnVisualStateChanged;
        public event Action OnDied;

        public DiegeticHealthModel(float maxHealth, float regenDelay, float regenDuration)
        {
            _maxHealth = maxHealth > 0f ? maxHealth : 1f;
            _regenDelay = regenDelay >= 0f ? regenDelay : 0f;
            _regenDuration = regenDuration > 0f ? regenDuration : 0.01f;
            _currentHealth = _maxHealth;
            _timeSinceLastDamage = _regenDelay;
            _currentStage = EvaluateStage(NormalizedHealth);
        }

        public void Configure(float maxHealth, float regenDelay, float regenDuration, bool resetCurrentHealth = false)
        {
            float clampedMax = maxHealth > 0f ? maxHealth : 1f;
            float previousNormalized = NormalizedHealth;

            _maxHealth = clampedMax;
            _regenDelay = regenDelay >= 0f ? regenDelay : 0f;
            _regenDuration = regenDuration > 0f ? regenDuration : 0.01f;

            if (resetCurrentHealth)
            {
                _currentHealth = _maxHealth;
                _timeSinceLastDamage = _regenDelay;
            }
            else
            {
                _currentHealth = Clamp(_currentHealth, 0f, _maxHealth);
            }

            DiegeticHealthStage newStage = EvaluateStage(NormalizedHealth);
            if (newStage != _currentStage || Math.Abs(NormalizedHealth - previousNormalized) > 0.0001f)
            {
                _currentStage = newStage;
                OnVisualStateChanged?.Invoke(_currentStage, NormalizedHealth);
            }
        }

        public void Damage(float amount)
        {
            if (amount <= 0f || !IsAlive)
            {
                return;
            }

            float previousHealth = _currentHealth;
            _currentHealth = Clamp(_currentHealth - amount, 0f, _maxHealth);
            _timeSinceLastDamage = 0f;

            NotifyIfChanged(previousHealth);

            if (!IsAlive)
            {
                OnDied?.Invoke();
            }
        }

        public void ResetHealth()
        {
            float previousHealth = _currentHealth;
            _currentHealth = _maxHealth;
            _timeSinceLastDamage = _regenDelay;

            NotifyIfChanged(previousHealth);
        }

        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f || !IsAlive || _currentHealth >= _maxHealth)
            {
                return;
            }

            _timeSinceLastDamage += deltaTime;
            if (_timeSinceLastDamage < _regenDelay)
            {
                return;
            }

            float regenRatePerSecond = _maxHealth / _regenDuration;
            float previousHealth = _currentHealth;
            _currentHealth = Clamp(_currentHealth + regenRatePerSecond * deltaTime, 0f, _maxHealth);

            NotifyIfChanged(previousHealth);
        }

        public static DiegeticHealthStage EvaluateStage(float normalizedHealth)
        {
            if (normalizedHealth > FullThreshold)
            {
                return DiegeticHealthStage.Full;
            }

            if (normalizedHealth > WornThreshold)
            {
                return DiegeticHealthStage.Worn;
            }

            if (normalizedHealth > PaleThreshold)
            {
                return DiegeticHealthStage.Pale;
            }

            return DiegeticHealthStage.Critical;
        }

        private void NotifyIfChanged(float previousHealth)
        {
            DiegeticHealthStage nextStage = EvaluateStage(NormalizedHealth);
            bool healthChanged = Math.Abs(_currentHealth - previousHealth) > 0.0001f;
            if (nextStage != _currentStage || healthChanged)
            {
                _currentStage = nextStage;
                OnVisualStateChanged?.Invoke(_currentStage, NormalizedHealth);
            }
        }

        private static float Clamp(float value, float min, float max)
        {
            if (value < min)
            {
                return min;
            }

            if (value > max)
            {
                return max;
            }

            return value;
        }
    }
}
