using UnityEngine;

/// <summary>Marks a collider as a damage zone that routes scaled damage to its owning enemy.</summary>
[DisallowMultipleComponent]
public sealed class FPSHeadshotHitbox : MonoBehaviour
{
    [SerializeField, Min(0.05f)] private float damageMultiplier = 2f;
    private FPSEnemy _owner;

    public float DamageMultiplier => damageMultiplier;

    public void Initialize(FPSEnemy owner, float multiplier)
    {
        _owner = owner;
        damageMultiplier = Mathf.Max(0.05f, multiplier);
    }

    public void ApplyDamage(float damage, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (_owner == null || _owner.IsDead || damage <= 0f) return;
        _owner.TakeDamage(damage * damageMultiplier, hitPoint, hitNormal);
    }

    // Called by Burntwax's separate asmdef without a compile-time dependency on FPS scripts.
    public void ApplyDamageFromGun(float damage)
    {
        Vector3 normal = _owner != null ? (transform.position - _owner.transform.position).normalized : Vector3.up;
        ApplyDamage(damage, transform.position, normal);
    }
}
