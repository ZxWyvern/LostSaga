using System;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using LostInFolds.Player;
using LostInFolds.Village;
using UnityEngine;

namespace LostInFolds.Combat
{
    /// <summary>
    /// Tier A primary weapon: Staple Pistol.
    /// Free-aim firing on LMB with unlimited ammo, gated by GameTuningConfig.PistolFireCooldown.
    /// </summary>
    public class StaplePistol : MonoBehaviour
    {
        [SerializeField] private GameTuningConfig _tuningConfig;
        [SerializeField] private PlayerInputReader _inputReader;
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private PauseController _pauseController;
        [SerializeField] private VillageManager _villageManager;
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private Transform _muzzlePoint;
        [SerializeField] private Projectile _projectilePrefab;
        [SerializeField] private float _projectileLifetime = 3f;
        [SerializeField, Min(0)] private int _initialPoolSize = 12;

        private float _cooldownRemaining;
        private SimpleObjectPool<Projectile> _projectilePool;
        private Action<Projectile> _releaseProjectileCallback;

        public event Action OnFired;

        public float CooldownRemaining => _cooldownRemaining;

        private void Awake()
        {
            if (_inputReader == null)
            {
                _inputReader = GetComponent<PlayerInputReader>();
            }

            if (_playerController == null)
            {
                _playerController = GetComponent<PlayerController>();
            }

            if (_gameManager == null)
            {
                _gameManager = FindFirstObjectByType<GameManager>();
            }

            _releaseProjectileCallback = ReleaseProjectile;
            EnsurePool();
        }

        private void OnDestroy()
        {
            _projectilePool?.Clear();
            _projectilePool = null;
        }

        private void Update()
        {
            if (_pauseController != null && _pauseController.IsPaused)
            {
                return;
            }

            if (_cooldownRemaining > 0f)
            {
                _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - Time.deltaTime);
            }

            if (_inputReader == null || !_inputReader.FireHeld)
            {
                return;
            }

            if (_cooldownRemaining <= 0f)
            {
                Fire();
            }
        }

        public void Fire()
        {
            if (_projectilePrefab == null)
            {
                return;
            }

            float baseDamage = _tuningConfig != null ? _tuningConfig.PistolDamage : 18f;
            float damageMultiplier = _villageManager != null ? _villageManager.GetDamageMultiplier() : 1f;
            float speed = _tuningConfig != null ? _tuningConfig.PistolProjectileSpeed : 18f;
            float cooldown = _tuningConfig != null ? _tuningConfig.PistolFireCooldown : 0.22f;

            Vector3 spawnPosition = _muzzlePoint != null ? _muzzlePoint.position : transform.position + transform.forward * 0.6f + Vector3.up * 0.6f;
            Vector3 direction = _playerController != null ? _playerController.AimDirection : transform.forward;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                direction = transform.forward;
            }
            direction.Normalize();

            EnsurePool();
            Projectile bolt = _projectilePool != null
                ? _projectilePool.Get(spawnPosition, Quaternion.LookRotation(direction, Vector3.up))
                : Instantiate(_projectilePrefab, spawnPosition, Quaternion.LookRotation(direction, Vector3.up));

            if (_projectilePool != null)
            {
                bolt.SetExpiredCallback(_releaseProjectileCallback);
            }

            bolt.Initialize(direction, speed, baseDamage * damageMultiplier, ProjectileTeam.Player, gameObject, _pauseController, _projectileLifetime);

            _cooldownRemaining = cooldown;
            OnFired?.Invoke();

            if (_gameManager != null && _gameManager.EventBus != null)
            {
                _gameManager.EventBus.Publish(new PlayerShotEvent(spawnPosition, direction));
            }
        }

        private void EnsurePool()
        {
            if (_releaseProjectileCallback == null)
            {
                _releaseProjectileCallback = ReleaseProjectile;
            }

            if (_projectilePool == null && _projectilePrefab != null)
            {
                _projectilePool = new SimpleObjectPool<Projectile>(_projectilePrefab, _initialPoolSize);
            }
        }

        private void ReleaseProjectile(Projectile projectile)
        {
            if (projectile == null)
            {
                return;
            }

            if (_projectilePool != null)
            {
                _projectilePool.Release(projectile);
                return;
            }

            Destroy(projectile.gameObject);
        }
    }
}
