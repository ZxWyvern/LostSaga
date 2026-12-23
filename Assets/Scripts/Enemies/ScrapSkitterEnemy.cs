using LostInFolds.Player;
using UnityEngine;

namespace LostInFolds.Enemies
{
    /// <summary>
    /// Tier B enemy: Scrap Skitter.
    /// Small paper beetle that skitters in a fast zig-zag approach, briefly telegraphs, then lunges.
    /// </summary>
    public class ScrapSkitterEnemy : EnemyBase
    {
        private enum SkitterState
        {
            Approach = 0,
            Telegraph = 1,
            Lunge = 2,
            Recover = 3
        }

        [SerializeField] private Transform _targetPlayer;
        [SerializeField] private float _detectionRange = 14f;
        [SerializeField] private float _lungeTriggerRange = 4.2f;
        [SerializeField] private float _zigzagFrequency = 6.5f;
        [SerializeField] private float _zigzagAmplitude = 0.75f;
        [SerializeField] private float _lungeSpeedMultiplier = 2.6f;
        [SerializeField] private float _lungeDuration = 0.28f;
        [SerializeField] private float _recoverDuration = 0.65f;
        [SerializeField] private float _contactCooldown = 0.7f;

        private SkitterState _state = SkitterState.Approach;
        private Vector3 _lungeDirection = Vector3.forward;
        private float _stateTimer;
        private float _contactCooldownRemaining;
        private Vector3 _baseScale;
        private float _phaseOffset;

        public void SetTargetPlayer(Transform player)
        {
            _targetPlayer = player;
        }

        protected override void Awake()
        {
            base.Awake();
            _baseScale = transform.localScale;
            _phaseOffset = Random.Range(0f, Mathf.PI * 2f);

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
            _contactCooldownRemaining = Mathf.Max(0f, _contactCooldownRemaining - dt);

            Vector3 toPlayer = _targetPlayer.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;

            switch (_state)
            {
                case SkitterState.Approach:
                    UpdateApproach(toPlayer, distance, dt);
                    break;
                case SkitterState.Telegraph:
                    UpdateTelegraph(dt);
                    break;
                case SkitterState.Lunge:
                    UpdateLunge(dt);
                    break;
                case SkitterState.Recover:
                    UpdateRecover(dt);
                    break;
            }
        }

        private void UpdateApproach(Vector3 toPlayer, float distance, float dt)
        {
            float speed = _statsConfig != null ? _statsConfig.MoveSpeed : 4.2f;
            if (distance > _detectionRange || distance <= 0.001f)
            {
                FinishStride(transform.forward, speed, _baseScale, dt);
                return;
            }

            Vector3 forward = toPlayer / distance;
            if (distance <= _lungeTriggerRange)
            {
                if (IsMidStride)
                {
                    FinishStride(transform.forward, speed, _baseScale, dt);
                    return;
                }

                _lungeDirection = forward;
                _state = SkitterState.Telegraph;
                _stateTimer = GetTelegraphSeconds();
                TriggerTelegraphTint(_stateTimer);
                transform.rotation = Quaternion.LookRotation(_lungeDirection, Vector3.up);
                return;
            }

            Vector3 right = new Vector3(-forward.z, 0f, forward.x);
            float zigzag = Mathf.Sin(Time.time * _zigzagFrequency + _phaseOffset) * _zigzagAmplitude;
            Vector3 moveDir = (forward + right * zigzag).normalized;
            MoveInStrides(moveDir, speed, _baseScale, dt);
            transform.rotation = Quaternion.LookRotation(moveDir, Vector3.up);
        }

        private void UpdateTelegraph(float dt)
        {
            _stateTimer -= dt;
            // Crouch / coil visual cue before lunge.
            Vector3 coiledScale = new Vector3(_baseScale.x * 1.18f, _baseScale.y * 0.72f, _baseScale.z * 0.85f);
            transform.localScale = Vector3.Lerp(transform.localScale, coiledScale, Mathf.Clamp01(14f * dt));

            if (_stateTimer <= 0f)
            {
                _state = SkitterState.Lunge;
                _stateTimer = _lungeDuration;
                transform.localScale = new Vector3(_baseScale.x * 0.82f, _baseScale.y * 0.92f, _baseScale.z * 1.32f);
            }
        }

        private void UpdateLunge(float dt)
        {
            _stateTimer -= dt;
            float baseSpeed = _statsConfig != null ? _statsConfig.MoveSpeed : 4.2f;
            float punch = GetBurstSpeedFactor(1f - _stateTimer / _lungeDuration);
            transform.position += _lungeDirection * (baseSpeed * _lungeSpeedMultiplier * punch * dt);

            if (_stateTimer <= 0f)
            {
                _state = SkitterState.Recover;
                _stateTimer = _recoverDuration;
            }
        }

        private void UpdateRecover(float dt)
        {
            _stateTimer -= dt;
            transform.localScale = Vector3.Lerp(transform.localScale, _baseScale, Mathf.Clamp01(10f * dt));

            if (_stateTimer <= 0f)
            {
                _state = SkitterState.Approach;
            }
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
