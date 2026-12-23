using LostInFolds.Combat;
using LostInFolds.Player;
using UnityEngine;

namespace LostInFolds.Enemies
{
    /// <summary>
    /// Tier A enemy: Ink Blob.
    /// Hops slowly toward the player and fires 1 medium-range ink ball projectile on cooldown.
    /// </summary>
    public class InkBlobEnemy : EnemyBase
    {
        [SerializeField] private Transform _targetPlayer;
        [SerializeField] private Projectile _inkBallPrefab;
        [SerializeField] private float _preferredRange = 6f;
        [SerializeField] private float _detectionRange = 16f;
        [SerializeField] private float _hopFrequency = 4f;
        [SerializeField] private float _hopHeight = 0.25f;
        [SerializeField] private float _contactCooldown = 0.8f;

        private float _attackCooldownRemaining;
        private float _contactCooldownRemaining;
        private float _telegraphTimerRemaining;
        private bool _isTelegraphing;
        private Vector3 _telegraphDirection = Vector3.forward;
        private Vector3 _baseScale;
        private float _baseY;

        public void SetTargetPlayer(Transform player)
        {
            _targetPlayer = player;
        }

        protected override void Awake()
        {
            base.Awake();
            _baseY = transform.position.y;
            _baseScale = transform.localScale;

            if (_targetPlayer == null)
            {
                PlayerHealth playerHealth = FindFirstObjectByType<PlayerHealth>();
                if (playerHealth != null)
                {
                    _targetPlayer = playerHealth.transform;
                }
            }

            _attackCooldownRemaining = _statsConfig != null ? _statsConfig.AttackCooldown * 0.5f : 1f;
        }

        protected override void Update()
        {
            base.Update();

            if (!IsAlive || IsStaggered || (_pauseController != null && _pauseController.IsPaused))
            {
                return;
            }

            if (_targetPlayer == null)
            {
                return;
            }

            float dt = Time.deltaTime;
            _attackCooldownRemaining = Mathf.Max(0f, _attackCooldownRemaining - dt);
            _contactCooldownRemaining = Mathf.Max(0f, _contactCooldownRemaining - dt);

            if (_isTelegraphing)
            {
                UpdateTelegraph(dt);
                return;
            }

            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale, Mathf.Clamp01(10f * dt));

            Vector3 toPlayer = _targetPlayer.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;

            if (distance > _detectionRange || distance <= 0.001f)
            {
                return;
            }

            Vector3 direction = toPlayer / distance;
            transform.rotation = Quaternion.LookRotation(direction, Vector3.up);

            float moveSpeed = _statsConfig != null ? _statsConfig.MoveSpeed : 2f;
            if (distance > _preferredRange)
            {
                Vector3 nextPosition = transform.position + direction * (moveSpeed * dt);
                nextPosition.y = _baseY + Mathf.Abs(Mathf.Sin(Time.time * _hopFrequency)) * _hopHeight;
                transform.position = nextPosition;
            }
            else
            {
                Vector3 pos = transform.position;
                pos.y = _baseY;
                transform.position = pos;
            }

            if (_attackCooldownRemaining <= 0f)
            {
                StartTelegraph(direction);
            }
        }

        private void StartTelegraph(Vector3 direction)
        {
            _isTelegraphing = true;
            _telegraphDirection = direction;
            _telegraphTimerRemaining = GetTelegraphSeconds();
            TriggerTelegraphTint(_telegraphTimerRemaining);
        }

        private void UpdateTelegraph(float dt)
        {
            _telegraphTimerRemaining -= dt;
            // Inflate slightly with Editor Red tint before spitting an ink ball.
            Vector3 inflatedScale = new Vector3(_baseScale.x * 1.24f, _baseScale.y * 1.18f, _baseScale.z * 1.24f);
            transform.localScale = Vector3.Lerp(transform.localScale, inflatedScale, Mathf.Clamp01(12f * dt));

            if (_telegraphTimerRemaining <= 0f)
            {
                _isTelegraphing = false;
                transform.localScale = _baseScale;
                FireInkBall(_telegraphDirection);
            }
        }

        private void FireInkBall(Vector3 direction)
        {
            if (_inkBallPrefab == null)
            {
                return;
            }

            float projectileSpeed = _statsConfig != null ? _statsConfig.ProjectileSpeed : 8f;
            float projectileDamage = _statsConfig != null ? _statsConfig.ProjectileDamage : 15f;
            float attackCooldown = _statsConfig != null ? _statsConfig.AttackCooldown : 2.2f;

            Vector3 spawnPos = transform.position + direction * 0.65f + Vector3.up * 0.5f;
            Projectile inkBall = Instantiate(_inkBallPrefab, spawnPos, Quaternion.LookRotation(direction, Vector3.up));
            inkBall.Initialize(direction, projectileSpeed, projectileDamage, ProjectileTeam.Enemy, gameObject, _pauseController);

            _attackCooldownRemaining = attackCooldown;
        }

        private void OnCollisionStay(Collision collision)
        {
            TryContactDamage(collision.collider);
        }

        private void OnTriggerStay(Collider other)
        {
            TryContactDamage(other);
        }

        private void TryContactDamage(Collider other)
        {
            if (!IsAlive || other == null || _contactCooldownRemaining > 0f)
            {
                return;
            }

            if (_pauseController != null && _pauseController.IsPaused)
            {
                return;
            }

            PlayerHealth playerHealth = other.GetComponentInParent<PlayerHealth>();
            if (playerHealth == null || !playerHealth.IsAlive)
            {
                return;
            }

            float contactDamage = _statsConfig != null ? _statsConfig.ContactDamage : 12f;
            playerHealth.TakeDamage(contactDamage, other.ClosestPoint(transform.position));
            _contactCooldownRemaining = _contactCooldown;
        }
    }
}
