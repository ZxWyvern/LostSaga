using UnityEngine;

namespace LostInFolds.Combat
{
    /// <summary>
    /// Common contract for entities that can receive damage from weapons or projectiles.
    /// </summary>
    public interface IDamageable
    {
        bool IsAlive { get; }
        void TakeDamage(float amount, Vector3 hitPoint);
    }
}
