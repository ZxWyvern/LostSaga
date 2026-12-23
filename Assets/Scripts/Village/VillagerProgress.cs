using System;

namespace LostInFolds.Village
{
    /// <summary>
    /// Immutable snapshot of permanent village progression for WebGL-safe serialization and comparison.
    /// </summary>
    public sealed class VillagerProgressSnapshot : IEquatable<VillagerProgressSnapshot>
    {
        public int RestoredVillagers { get; }
        public int BankedPaper { get; }
        public int DodgeLevel { get; }
        public int HealthLevel { get; }
        public int DamageLevel { get; }

        public VillagerProgressSnapshot(
            int restoredVillagers,
            int bankedPaper,
            int dodgeLevel,
            int healthLevel,
            int damageLevel)
        {
            RestoredVillagers = restoredVillagers;
            BankedPaper = bankedPaper;
            DodgeLevel = dodgeLevel;
            HealthLevel = healthLevel;
            DamageLevel = damageLevel;
        }

        public bool Equals(VillagerProgressSnapshot other)
        {
            if (other is null)
            {
                return false;
            }

            if (ReferenceEquals(this, other))
            {
                return true;
            }

            return RestoredVillagers == other.RestoredVillagers
                && BankedPaper == other.BankedPaper
                && DodgeLevel == other.DodgeLevel
                && HealthLevel == other.HealthLevel
                && DamageLevel == other.DamageLevel;
        }

        public override bool Equals(object obj)
        {
            return Equals(obj as VillagerProgressSnapshot);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = RestoredVillagers;
                hash = (hash * 397) ^ BankedPaper;
                hash = (hash * 397) ^ DodgeLevel;
                hash = (hash * 397) ^ HealthLevel;
                hash = (hash * 397) ^ DamageLevel;
                return hash;
            }
        }
    }

    /// <summary>
    /// Pure C# domain model for permanent villager restoration and upgrade multipliers.
    /// Restored villagers persist even when a subsequent run fails.
    /// </summary>
    public sealed class VillagerProgress
    {
        public const int DefaultMaxVillagers = 3;

        private readonly int _maxVillagers;
        private readonly float _dodgeUpgradeCooldownMultiplier;
        private readonly float _healthUpgradeBonus;
        private readonly float _damageUpgradeMultiplier;

        private int _restoredVillagers;
        private int _bankedPaper;
        private int _dodgeLevel;
        private int _healthLevel;
        private int _damageLevel;

        public int RestoredVillagers => _restoredVillagers;
        public int MaxVillagers => _maxVillagers;
        public int BankedPaper => _bankedPaper;
        public int DodgeLevel => _dodgeLevel;
        public int HealthLevel => _healthLevel;
        public int DamageLevel => _damageLevel;

        public VillagerProgress(
            int maxVillagers = DefaultMaxVillagers,
            float dodgeUpgradeCooldownMultiplier = 0.8f,
            float healthUpgradeBonus = 25f,
            float damageUpgradeMultiplier = 1.25f)
        {
            _maxVillagers = Math.Max(1, maxVillagers);
            _dodgeUpgradeCooldownMultiplier = Math.Max(0.1f, Math.Min(1f, dodgeUpgradeCooldownMultiplier));
            _healthUpgradeBonus = Math.Max(0f, healthUpgradeBonus);
            _damageUpgradeMultiplier = Math.Max(1f, damageUpgradeMultiplier);
        }

        public void SetBankedPaper(int amount)
        {
            _bankedPaper = Math.Max(0, amount);
        }

        public void AddBankedPaper(int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            _bankedPaper += amount;
        }

        public bool TryRestoreNextVillager(int cost)
        {
            if (cost < 0 || _restoredVillagers >= _maxVillagers || _bankedPaper < cost)
            {
                return false;
            }

            _bankedPaper -= cost;
            _restoredVillagers++;
            return true;
        }

        public void ApplyUpgrade(UpgradeType upgradeType)
        {
            switch (upgradeType)
            {
                case UpgradeType.FasterDodge:
                    _dodgeLevel++;
                    break;
                case UpgradeType.MaxHealth:
                    _healthLevel++;
                    break;
                case UpgradeType.DamageBoost:
                    _damageLevel++;
                    break;
            }
        }

        public float GetDodgeCooldownMultiplier()
        {
            return (float)Math.Pow(_dodgeUpgradeCooldownMultiplier, _dodgeLevel);
        }

        public float GetMaxHealthBonus()
        {
            return _healthLevel * _healthUpgradeBonus;
        }

        public float GetDamageMultiplier()
        {
            return (float)Math.Pow(_damageUpgradeMultiplier, _damageLevel);
        }

        public VillagerProgressSnapshot CreateSnapshot()
        {
            return new VillagerProgressSnapshot(
                _restoredVillagers,
                _bankedPaper,
                _dodgeLevel,
                _healthLevel,
                _damageLevel);
        }

        public void RestoreFromSnapshot(VillagerProgressSnapshot snapshot)
        {
            if (snapshot == null)
            {
                return;
            }

            _restoredVillagers = Math.Max(0, Math.Min(_maxVillagers, snapshot.RestoredVillagers));
            _bankedPaper = Math.Max(0, snapshot.BankedPaper);
            _dodgeLevel = Math.Max(0, snapshot.DodgeLevel);
            _healthLevel = Math.Max(0, snapshot.HealthLevel);
            _damageLevel = Math.Max(0, snapshot.DamageLevel);
        }
    }
}
