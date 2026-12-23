using UnityEngine;

namespace LostInFolds.Data
{
    /// <summary>
    /// Per-enemy balancing data for Ink Blob (Tier A) and future Tier B enemies.
    /// </summary>
    [CreateAssetMenu(fileName = "EnemyStats", menuName = "Lost in Folds/Enemy Stats Config")]
    public sealed class EnemyStatsConfig : ScriptableObject
    {
        [SerializeField] private string enemyName = "Ink Blob";
        [SerializeField, Min(1f)] private float maxHealth = 45f;
        [SerializeField, Min(0f)] private float contactDamage = 15f;
        [SerializeField, Min(0f)] private float moveSpeed = 2.2f;
        [SerializeField, Min(0.1f)] private float attackCooldown = 2.2f;
        [SerializeField, Min(0f)] private float projectileSpeed = 9f;
        [SerializeField, Min(0f)] private float projectileDamage = 15f;
        [SerializeField, Min(0)] private int paperDropCount = 2;

        public string EnemyName => enemyName;
        public float MaxHealth => maxHealth;
        public float ContactDamage => contactDamage;
        public float MoveSpeed => moveSpeed;
        public float AttackCooldown => attackCooldown;
        public float ProjectileSpeed => projectileSpeed;
        public float ProjectileDamage => projectileDamage;
        public int PaperDropCount => paperDropCount;
    }
}
