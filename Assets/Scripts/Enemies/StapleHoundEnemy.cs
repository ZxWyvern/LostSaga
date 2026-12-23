using LostInFolds.Player;
using UnityEngine;

namespace LostInFolds.Enemies
{
    /// <summary>
    /// Tier B enemy: Staple Hound.
    /// Sturdy cardboard hound that crouches with an Editor Red telegraph before charging
    /// straight forward and biting at close range.
    /// </summary>
    public class StapleHoundEnemy : EnemyBase
    {
        private enum HoundState
        {
            Chase = 0,
            Telegraph = 1,
            Charge = 2,
            Recover = 3
        }

        [SerializeField] private Transform _targetPlayer;
        [SerializeField] private float _detectionRange = 16f;
        [SerializeField] private float _chargeTriggerRange = 7f;
        [SerializeField] private float _chargeSpeedMultiplier = 2.8f;
        [SerializeField] private float _chargeDuration = 0.5f;
        [SerializeField] private float _recoverDuration = 0.9f;
        [SerializeField] private float _biteCooldown = 0.85f;

        private HoundState _state = HoundState.Chase;
        private Vector3 _chargeDirection = Vector3.forward;
        private float _stateTimer;
        private float _biteCooldownRemaining;
        private Vector3 _baseScale;

        public void SetTargetPlayer(Transform player)
        {
            _targetPlayer = player;
        }

        protected override void Awake()
        {
            base.Awake();
            _baseScale = transform.localScale;

            if (_targetPlayer == null)
            {
                PlayerHealth playerHealth = FindFirstObjectByType<PlayerHealth>();
                if (playerHealth != null)
                {
                    _targetPlayer = playerHealth.transform;
                }
            }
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
            _biteCooldownRemaining = Mathf.Max(0f, _biteCooldownRemaining - dt);

            Vector3 toPlayer = _targetPlayer.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;

            switch (_state)
            {
                case HoundState.Chase:
                    UpdateChase(toPlayer, distance, dt);
                    break;
                case HoundState.Telegraph:
                    UpdateTelegraph(dt);
                    break;
                case HoundState.Charge:
                    UpdateCharge(dt);
                    break;
                case HoundState.Recover:
                    UpdateRecover(dt);
                    break;
            }
        }

        private void UpdateChase(Vector3 toPlayer, float distance, float dt)
        {
            float speed = _statsConfig != null ? _statsConfig.MoveSpeed : 2.8f;
            if (distance > _detectionRange || distance <= 0.001f)
            {
                FinishStride(transform.forward, speed, _baseScale, dt);
                return;
            }

            Vector3 forward = toPlayer / distance;
            transform.rotation = Quaternion.LookRotation(forward, Vector3.up);

            if (distance <= _chargeTriggerRange)
            {
                if (IsMidStride)
                {
                    FinishStride(forward, speed, _baseScale, dt);
                    return;
                }

                _chargeDirection = forward;
                _state = HoundState.Telegraph;
                _stateTimer = GetTelegraphSeconds();
                TriggerTelegraphTint(_stateTimer);
                return;
            }

            MoveInStrides(forward, speed, _baseScale, dt);
        }

        private void UpdateTelegraph(float dt)
        {
            _stateTimer -= dt;
            // Crouch back with Editor Red glint before straight charge.
            Vector3 crouchScale = new Vector3(_baseScale.x * 1.15f, _baseScale.y * 0.72f, _baseScale.z * 0.88f);
            transform.localScale = Vector3.Lerp(transform.localScale, crouchScale, Mathf.Clamp01(14f * dt));

            if (_stateTimer <= 0f)
            {
                _state = HoundState.Charge;
                _stateTimer = _chargeDuration;
                transform.localScale = new Vector3(_baseScale.x * 0.9f, _baseScale.y * 0.95f, _baseScale.z * 1.28f);
            }
        }

        private void UpdateCharge(float dt)
        {
            _stateTimer -= dt;
            float baseSpeed = _statsConfig != null ? _statsConfig.MoveSpeed : 2.8f;
            float punch = GetBurstSpeedFactor(1f - _stateTimer / _chargeDuration);
            transform.position += _chargeDirection * (baseSpeed * _chargeSpeedMultiplier * punch * dt);

            if (_stateTimer <= 0f)
            {
                _state = HoundState.Recover;
                _stateTimer = _recoverDuration;
            }
        }

        private void UpdateRecover(float dt)
        {
            _stateTimer -= dt;
            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale, Mathf.Clamp01(8f * dt));

            if (_stateTimer <= 0f)
            {
                _state = HoundState.Chase;
            }
        }

        private void OnCollisionStay(Collision collision)
        {
            TryBiteDamage(collision.collider);
        }

        private void OnTriggerStay(Collider other)
        {
            TryBiteDamage(other);
        }

        private void TryBiteDamage(Collider other)
        {
            if (!IsAlive || other == null || _biteCooldownRemaining > 0f)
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

            float biteDamage = _statsConfig != null ? _statsConfig.ContactDamage : 20f;
            playerHealth.TakeDamage(biteDamage, other.ClosestPoint(transform.position));
            _biteCooldownRemaining = _biteCooldown;
        }
    }
}
