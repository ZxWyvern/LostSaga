using System.Collections.Generic;
using LostInFolds.Core;
using LostInFolds.Core.Events;
using LostInFolds.Data;
using LostInFolds.Enemies;
using LostInFolds.Player;
using LostInFolds.Village;
using UnityEngine;

namespace LostInFolds.Combat
{
    /// <summary>
    /// Tier B secondary attack: Ruler Slash (RMB).
    /// Arc melee slash that damages IDamageable enemies in range and reflects enemy ink projectiles
    /// back toward their attacker. Applies melee speed penalty via IsSlashing and triggers brief hitstop.
    /// </summary>
    public class RulerSlash : MonoBehaviour
    {
        [SerializeField] private GameTuningConfig _tuningConfig;
        [SerializeField] private PlayerInputReader _inputReader;
        [SerializeField] private PlayerController _playerController;
        [SerializeField] private PauseController _pauseController;
        [SerializeField] private VillageManager _villageManager;
        [SerializeField] private HitstopController _hitstopController;
        [SerializeField] private GameManager _gameManager;
        [SerializeField] private Transform _slashOrigin;
        [SerializeField] private float _slashDurationSeconds = 0.2f;
        [SerializeField] private float _slashArcDegrees = 110f;
        [SerializeField] private float _reflectSpeedMultiplier = 1.35f;

        private float _cooldownRemaining;
        private float _slashTimerRemaining;
        private InputBuffer _slashBuffer;
        private readonly HashSet<IDamageable> _hitTargetsThisSwing = new HashSet<IDamageable>();

        public bool IsSlashing => _slashTimerRemaining > 0f;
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

            if (_hitstopController == null)
            {
                _hitstopController = GetComponent<HitstopController>();
            }

            if (_gameManager == null)
            {
                _gameManager = FindFirstObjectByType<GameManager>();
            }

            float bufferSeconds = _tuningConfig != null ? _tuningConfig.InputBufferSeconds : 0.12f;
            _slashBuffer = new InputBuffer(bufferSeconds);
        }

        private void Update()
        {
            if (_pauseController != null && _pauseController.IsPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (_cooldownRemaining > 0f)
            {
                _cooldownRemaining = Mathf.Max(0f, _cooldownRemaining - dt);
            }

            _slashBuffer?.Tick(dt);

            if (_slashTimerRemaining > 0f)
            {
                _slashTimerRemaining = Mathf.Max(0f, _slashTimerRemaining - dt);
                PerformSlashCheck();
            }

            if (_inputReader != null && _inputReader.SlashPressedThisFrame)
            {
                _slashBuffer.SetDuration(_tuningConfig != null ? _tuningConfig.InputBufferSeconds : 0.12f);
                _slashBuffer.Buffer();
            }

            if (_slashBuffer.IsBuffered && _cooldownRemaining <= 0f && _slashBuffer.Consume())
            {
                StartSlash();
            }
        }

        public void StartSlash()
        {
            float cooldown = _tuningConfig != null ? _tuningConfig.RulerSlashCooldown : 0.45f;
            _cooldownRemaining = cooldown;
            _slashTimerRemaining = _slashDurationSeconds;
            _hitTargetsThisSwing.Clear();

            PerformSlashCheck();
        }

        private void PerformSlashCheck()
        {
            Vector3 origin = _slashOrigin != null ? _slashOrigin.position : transform.position + Vector3.up * 0.5f;
            Vector3 forward = _playerController != null ? _playerController.AimDirection : transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude <= 0.0001f)
            {
                forward = transform.forward;
            }
            forward.Normalize();

            float range = _tuningConfig != null ? _tuningConfig.RulerSlashRange : 2.2f;
            float baseDamage = _tuningConfig != null ? _tuningConfig.RulerSlashDamage : 20f;
            float damageMultiplier = _villageManager != null ? _villageManager.GetDamageMultiplier() : 1f;
            float halfArcCos = Mathf.Cos(_slashArcDegrees * 0.5f * Mathf.Deg2Rad);

            Collider[] hits = Physics.OverlapSphere(origin, range);
            bool landedImpact = false;

            for (int i = 0; i < hits.Length; i++)
            {
                Collider col = hits[i];
                if (col == null || col.gameObject == gameObject || col.transform.IsChildOf(transform))
                {
                    continue;
                }

                Vector3 toTarget = col.transform.position - origin;
                toTarget.y = 0f;
                if (toTarget.sqrMagnitude > 0.001f && Vector3.Dot(forward, toTarget.normalized) < halfArcCos)
                {
                    continue;
                }

                Projectile projectile = col.GetComponent<Projectile>();
                if (projectile != null && projectile.Team == ProjectileTeam.Enemy)
                {
                    Vector3 reflectDirection = ComputeReflectDirection(projectile, forward);
                    projectile.Reflect(reflectDirection, _reflectSpeedMultiplier, gameObject);
                    if (_gameManager != null && _gameManager.EventBus != null)
                    {
                        _gameManager.EventBus.Publish(new ProjectileReflectedEvent(projectile.transform.position, reflectDirection));
                    }

                    landedImpact = true;
                    continue;
                }

                IDamageable damageable = col.GetComponentInParent<IDamageable>();
                if (damageable != null && damageable.IsAlive && !_hitTargetsThisSwing.Contains(damageable))
                {
                    bool isPlayer = col.CompareTag("Player") || col.GetComponentInParent<PlayerHealth>() != null;
                    if (isPlayer)
                    {
                        continue;
                    }

                    _hitTargetsThisSwing.Add(damageable);
                    Vector3 hitPoint = col.ClosestPoint(origin);
                    damageable.TakeDamage(baseDamage * damageMultiplier, hitPoint);

                    EnemyBase enemy = col.GetComponentInParent<EnemyBase>();
                    if (enemy != null && enemy.IsAlive)
                    {
                        Vector3 knockbackDir = enemy.transform.position - origin;
                        knockbackDir.y = 0f;
                        if (knockbackDir.sqrMagnitude <= 0.001f)
                        {
                            knockbackDir = forward;
                        }

                        float knockbackForce = _tuningConfig != null ? _tuningConfig.KnockbackForce : 6.5f;
                        float stunSeconds = _tuningConfig != null ? _tuningConfig.EnemyStunSeconds : 0.35f;
                        enemy.ApplyStagger(knockbackDir.normalized, knockbackForce, stunSeconds);
                    }

                    landedImpact = true;
                }
            }

            if (landedImpact && _hitstopController != null)
            {
                _hitstopController.TriggerHitstop();
            }
        }

        private static Vector3 ComputeReflectDirection(Projectile projectile, Vector3 fallbackForward)
        {
            if (projectile.Owner != null)
            {
                Vector3 toOwner = projectile.Owner.transform.position - projectile.transform.position;
                toOwner.y = 0f;
                if (toOwner.sqrMagnitude > 0.001f)
                {
                    return toOwner.normalized;
                }
            }

            Vector3 fallback = fallbackForward;
            fallback.y = 0f;
            return fallback.sqrMagnitude > 0.001f ? fallback.normalized : Vector3.forward;
        }
    }
}
