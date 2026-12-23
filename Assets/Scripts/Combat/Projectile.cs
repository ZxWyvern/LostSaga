using System;
using LostInFolds.Core;
using UnityEngine;

namespace LostInFolds.Combat
{
    public enum ProjectileTeam
    {
        Player = 0,
        Enemy = 1
    }

    /// <summary>
    /// WebGL-safe projectile for Staple Pistol bolts and Enemy ink balls.
    /// Supports reflection via RulerSlash (Tier B).
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Projectile : MonoBehaviour
    {
        [SerializeField] private float _maxLifetimeSeconds = 3.5f;
        [SerializeField] private float _hitRadius = 0.25f;

        private Vector3 _direction = Vector3.forward;
        private float _speed;
        private float _damage;
        private float _elapsedLifetime;
        private ProjectileTeam _team;
        private GameObject _owner;
        private PauseController _pauseController;
        private bool _isReflected;
        private bool _initialized;
        private Action<Projectile> _expiredCallback;

        public event Action<Projectile> OnExpired;

        public ProjectileTeam Team => _team;
        public GameObject Owner => _owner;
        public bool IsReflected => _isReflected;
        public float Speed => _speed;

        /// <summary>
        /// Assigns a cached return-to-pool callback invoked instead of Destroy when the projectile expires or hits.
        /// </summary>
        public void SetExpiredCallback(Action<Projectile> callback)
        {
            _expiredCallback = callback;
        }

        public void Initialize(
            Vector3 direction,
            float speed,
            float damage,
            ProjectileTeam team,
            GameObject owner,
            PauseController pauseController = null,
            float maxLifetimeSeconds = 3.5f)
        {
            Vector3 flatDirection = new Vector3(direction.x, 0f, direction.z);
            _direction = flatDirection.sqrMagnitude > 0.0001f ? flatDirection.normalized : Vector3.forward;
            _speed = speed;
            _damage = damage;
            _team = team;
            _owner = owner;
            _pauseController = pauseController;
            _maxLifetimeSeconds = maxLifetimeSeconds > 0f ? maxLifetimeSeconds : _maxLifetimeSeconds;
            _elapsedLifetime = 0f;
            _isReflected = false;
            _initialized = true;

            transform.forward = _direction;
        }

        /// <summary>
        /// Reflects an enemy ink projectile back as a player-owned projectile (Tier B Ruler Slash).
        /// </summary>
        public void Reflect(Vector3 newDirection, float speedMultiplier, GameObject newOwner = null)
        {
            Vector3 flatDirection = new Vector3(newDirection.x, 0f, newDirection.z);
            if (flatDirection.sqrMagnitude > 0.0001f)
            {
                _direction = flatDirection.normalized;
                transform.forward = _direction;
            }

            _team = ProjectileTeam.Player;
            _speed *= speedMultiplier > 0f ? speedMultiplier : 1f;
            _elapsedLifetime = 0f;
            _isReflected = true;

            if (newOwner != null)
            {
                _owner = newOwner;
            }
        }

        private void Awake()
        {
            Collider col = GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = true;
            }
        }

        private void Update()
        {
            if (!_initialized)
            {
                return;
            }

            if (_pauseController != null && _pauseController.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            _elapsedLifetime += dt;
            if (_elapsedLifetime >= _maxLifetimeSeconds)
            {
                Expire();
                return;
            }

            Vector3 step = _direction * (_speed * dt);
            float stepDistance = step.magnitude;

            if (stepDistance > 0f && Physics.SphereCast(transform.position, _hitRadius, _direction, out RaycastHit hit, stepDistance))
            {
                HandleCollision(hit.collider, hit.point);
                return;
            }

            transform.position += step;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!_initialized)
            {
                return;
            }

            HandleCollision(other, transform.position);
        }

        private void HandleCollision(Collider other, Vector3 hitPoint)
        {
            if (other == null || other.isTrigger)
            {
                return;
            }

            if (_owner != null && (other.gameObject == _owner || other.transform.IsChildOf(_owner.transform)))
            {
                return;
            }

            IDamageable damageable = other.GetComponentInParent<IDamageable>();
            if (damageable != null)
            {
                if (!CanHit(other.gameObject))
                {
                    return;
                }

                damageable.TakeDamage(_damage, hitPoint);
                Expire();
                return;
            }

            Expire();
        }

        private void Expire()
        {
            _initialized = false;
            _elapsedLifetime = 0f;

            if (OnExpired != null)
            {
                OnExpired.Invoke(this);
                return;
            }

            if (_expiredCallback != null)
            {
                _expiredCallback.Invoke(this);
                return;
            }

            Destroy(gameObject);
        }

        private bool CanHit(GameObject target)
        {
            if (target == null)
            {
                return false;
            }

            bool targetIsPlayer = target.CompareTag("Player") || target.GetComponentInParent<Player.PlayerHealth>() != null;
            if (_team == ProjectileTeam.Player)
            {
                return !targetIsPlayer;
            }

            return targetIsPlayer;
        }
    }
}
