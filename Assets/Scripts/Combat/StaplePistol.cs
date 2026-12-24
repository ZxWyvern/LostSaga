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

            Vector3 direction = _playerController != null ? _playerController.AimDirection : transform.forward;
            direction.y = 0f;
            if (direction.sqrMagnitude <= 0.0001f)
            {
                direction = transform.forward;
            }
            direction.Normalize();
            Vector3 spawnPosition = GetMuzzlePosition(direction);

            EnsurePool();
            Projectile bolt = _projectilePool != null
                ? _projectilePool.Get(spawnPosition, Quaternion.LookRotation(direction, Vector3.up))
                : Instantiate(_projectilePrefab, spawnPosition, Quaternion.LookRotation(direction, Vector3.up));

            if (_projectilePool != null)
            {
                bolt.SetExpiredCallback(_releaseProjectileCallback);
            }

            EnsureBoltTrail(bolt);
            bolt.Initialize(direction, speed, baseDamage * damageMultiplier, ProjectileTeam.Player, gameObject, _pauseController, _projectileLifetime);

            _cooldownRemaining = cooldown;
            OnFired?.Invoke();

            if (_gameManager != null && _gameManager.EventBus != null)
            {
                _gameManager.EventBus.Publish(new PlayerShotEvent(spawnPosition, direction));
            }
        }

        /// <summary>
        /// The body may still be turning towards the shot, but the stapler already points there:
        /// keep the muzzle's height and distance, and take the direction of the shot.
        /// </summary>
        private Vector3 GetMuzzlePosition(Vector3 direction)
        {
            Vector3 offset = _muzzlePoint != null
                ? _muzzlePoint.position - transform.position
                : transform.forward * 0.6f + Vector3.up * 0.6f;
            float distance = new Vector2(offset.x, offset.z).magnitude;
            return transform.position + direction * distance + Vector3.up * offset.y;
        }

        private void EnsureBoltTrail(Projectile bolt)
        {
            if (bolt == null)
            {
                return;
            }

            TrailRenderer trail = bolt.GetComponent<TrailRenderer>();
            if (trail == null)
            {
                trail = bolt.gameObject.AddComponent<TrailRenderer>();
                trail.time = 0.075f;
                trail.minVertexDistance = 0.05f;
                trail.startWidth = 0.06f;
                trail.endWidth = 0.0f;
                trail.numCapVertices = 2;
                trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                trail.receiveShadows = false;

                MeshRenderer renderer = bolt.GetComponent<MeshRenderer>();
                if (renderer != null && renderer.sharedMaterial != null)
                {
                    trail.sharedMaterial = renderer.sharedMaterial;
                }

                Gradient gradient = new Gradient();
                gradient.SetKeys(
                    new[]
                    {
                        new GradientColorKey(new Color(0.957f, 0.922f, 0.867f), 0f),
                        new GradientColorKey(new Color(0.478f, 0.553f, 0.651f), 1f)
                    },
                    new[]
                    {
                        new GradientAlphaKey(0.85f, 0f),
                        new GradientAlphaKey(0f, 1f)
                    });
                trail.colorGradient = gradient;
                bolt.RefreshTrailReference();
            }

            trail.Clear();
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
