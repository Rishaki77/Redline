using UnityEngine;

/// <summary>
/// Interface for anything that can take damage.
/// Implement this on Enemy, Destructible, etc.
/// </summary>
public interface IDamageable
{
    void TakeDamage(float damage, Vector3 hitPoint, Vector3 hitNormal);
}
