using UnityEngine;

namespace LostInFolds.Data
{
    /// <summary>
    /// Centralized balancing parameters for Lost in Folds MVP.
    /// Avoid hardcoding these tuning values inside gameplay scripts.
    /// </summary>
    [CreateAssetMenu(fileName = "DefaultGameTuning", menuName = "Lost in Folds/Game Tuning Config")]
    public sealed class GameTuningConfig : ScriptableObject
    {
        [Header("Player Movement & Dodge")]
        [SerializeField, Min(0.1f)] private float moveSpeed = 5f;
        [Tooltip("Only used by players with walk/run enabled; running uses Move Speed.")]
        [SerializeField, Min(0.1f)] private float walkSpeed = 2.4f;
        [Tooltip("Seconds from standing to Move Speed. Only used by players with smooth acceleration enabled.")]
        [SerializeField, Min(0.01f)] private float accelerationSeconds = 0.14f;
        [Tooltip("Seconds from Move Speed to standing. Only used by players with smooth acceleration enabled.")]
        [SerializeField, Min(0.01f)] private float decelerationSeconds = 0.12f;
        [SerializeField, Range(0.1f, 1f)] private float meleeSpeedMultiplier = 0.7f;
        [SerializeField, Min(0.05f)] private float dodgeDuration = 0.25f;
        [SerializeField, Min(0f)] private float dodgeIFrames = 0.2f;
        [SerializeField, Min(0.1f)] private float dodgeDistance = 3f;
        [SerializeField, Min(0.05f)] private float dodgeCooldown = 0.6f;

        [Header("Feel & Diegetic Health")]
        [SerializeField, Min(0f)] private float hitstopDuration = 0.05f;
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField, Min(0f)] private float regenDelay = 4f;
        [SerializeField, Min(0.1f)] private float regenDuration = 6f;

        [Header("The Eraser")]
        [SerializeField, Min(0.5f)] private float eraserSecondsPerRoom = 8f;
        [SerializeField, Min(0f)] private float eraserKillStallSeconds = 2f;
        [SerializeField, Min(0f)] private float eraserMaxStallPerRoom = 6f;
        [SerializeField, Min(0f)] private float eraserWarningSeconds = 2f;

        [Header("Combat (Staple Pistol & Ruler Slash)")]
        [SerializeField, Min(0f)] private float pistolDamage = 18f;
        [SerializeField, Min(0.05f)] private float pistolFireCooldown = 0.22f;
        [SerializeField, Min(1f)] private float pistolProjectileSpeed = 18f;
        [SerializeField, Min(0f)] private float rulerSlashDamage = 20f;
        [SerializeField, Min(0.05f)] private float rulerSlashCooldown = 0.45f;
        [SerializeField, Min(0.1f)] private float rulerSlashRange = 2.2f;

        [Header("Village Progression & Upgrades")]
        [SerializeField, Range(0.1f, 1f)] private float dodgeUpgradeCooldownMultiplier = 0.8f;
        [SerializeField, Min(0f)] private float healthUpgradeBonus = 25f;
        [SerializeField, Min(1f)] private float damageUpgradeMultiplier = 1.25f;
        [SerializeField, Min(1)] private int paperPerVillager = 10;

        [Header("Game Feel & Camera")]
        [SerializeField, Min(0f)] private float inputBufferSeconds = 0.12f;
        [SerializeField, Min(0f)] private float knockbackForce = 6.5f;
        [SerializeField, Min(0f)] private float enemyTelegraphSeconds = 0.35f;
        [SerializeField, Min(0f)] private float enemyStunSeconds = 0.35f;
        [SerializeField, Min(0.01f)] private float cameraFollowSmoothSeconds = 0.25f;
        [SerializeField, Min(1f)] private float cameraChaseZoomOutMultiplier = 1.10f;

        [Header("Book Page Turn")]
        [SerializeField, Min(0.05f)] private float pageFoldSeconds = 0.6f;
        [SerializeField, Min(0.1f)] private float pageTurnSeconds = 1.5f;
        [SerializeField, Min(0.05f)] private float pageUnfoldSeconds = 1.5f;
        [Tooltip("How far pop-ups spring past full height. 0 = no bounce.")]
        [SerializeField, Range(0f, 4f)] private float pagePopOvershoot = 1.7f;
        [Tooltip("Wide view of the whole book while the page changes.")]
        [SerializeField, Range(10f, 90f)] private float pageTurnFieldOfView = 46f;
        [Tooltip("Time to pull back to the wide view, and to push in on Kimi again.")]
        [SerializeField, Min(0.05f)] private float pageZoomSeconds = 0.8f;

        [Header("Climbing")]
        [SerializeField, Min(0.1f)] private float cliffClimbSeconds = 0.85f;
        [SerializeField, Min(0.1f)] private float cliffHopSeconds = 0.55f;

        public float MoveSpeed => moveSpeed;
        public float WalkSpeed => walkSpeed;
        public float AccelerationSeconds => accelerationSeconds;
        public float DecelerationSeconds => decelerationSeconds;
        public float MeleeSpeedMultiplier => meleeSpeedMultiplier;
        public float DodgeDuration => dodgeDuration;
        public float DodgeIFrames => dodgeIFrames;
        public float DodgeDistance => dodgeDistance;
        public float DodgeCooldown => dodgeCooldown;

        public float HitstopDuration => hitstopDuration;
        public float MaxHealth => maxHealth;
        public float RegenDelay => regenDelay;
        public float RegenDuration => regenDuration;

        public float EraserSecondsPerRoom => eraserSecondsPerRoom;
        public float EraserKillStallSeconds => eraserKillStallSeconds;
        public float EraserMaxStallPerRoom => eraserMaxStallPerRoom;
        public float EraserWarningSeconds => eraserWarningSeconds;

        public float PistolDamage => pistolDamage;
        public float PistolFireCooldown => pistolFireCooldown;
        public float PistolProjectileSpeed => pistolProjectileSpeed;
        public float RulerSlashDamage => rulerSlashDamage;
        public float RulerSlashCooldown => rulerSlashCooldown;
        public float RulerSlashRange => rulerSlashRange;

        public float DodgeUpgradeCooldownMultiplier => dodgeUpgradeCooldownMultiplier;
        public float HealthUpgradeBonus => healthUpgradeBonus;
        public float DamageUpgradeMultiplier => damageUpgradeMultiplier;
        public int PaperPerVillager => paperPerVillager;

        public float InputBufferSeconds => inputBufferSeconds;
        public float KnockbackForce => knockbackForce;
        public float EnemyTelegraphSeconds => enemyTelegraphSeconds;
        public float EnemyStunSeconds => enemyStunSeconds;
        public float CameraFollowSmoothSeconds => cameraFollowSmoothSeconds;
        public float CameraChaseZoomOutMultiplier => cameraChaseZoomOutMultiplier;

        public float PageFoldSeconds => pageFoldSeconds;
        public float PageTurnSeconds => pageTurnSeconds;
        public float PageUnfoldSeconds => pageUnfoldSeconds;
        public float PagePopOvershoot => pagePopOvershoot;
        public float PageTurnFieldOfView => pageTurnFieldOfView;
        public float CliffClimbSeconds => cliffClimbSeconds;
        public float CliffHopSeconds => cliffHopSeconds;
        public float PageZoomSeconds => pageZoomSeconds;
    }
}
