using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Short-range area melee hitbox shared by the player and enemy NPCs.
/// The player activates it with a dedicated input; enemies call PerformHit from AI.
/// </summary>
[DisallowMultipleComponent]
public class FPSAreaDamageHitbox : MonoBehaviour
{
    [Header("Attack")]
    [SerializeField] private bool playerControlled = true;
    [SerializeField] private float damage = 35f;
    [SerializeField] private float radius = 1.35f;
    [SerializeField] private float forwardOffset = 0.7f;
    [SerializeField] private float verticalOffset = 1.0f;
    [Range(0f, 180f)]
    [SerializeField] private float arcDegrees = 120f;
    [SerializeField] private float cooldown = 0.7f;
    [SerializeField] private LayerMask targetLayers = ~0;

    [Header("Player Input")]
    [SerializeField] private string inputBinding = "<Keyboard>/f";

    private InputAction _meleeAction;
    private float _nextAttackTime = -999f;
    private readonly HashSet<int> _damagedTargets = new HashSet<int>();

    private void OnEnable()
    {
        if (!playerControlled) return;

        _meleeAction = new InputAction("Melee", InputActionType.Button, inputBinding);
        _meleeAction.performed += OnMeleePerformed;
        _meleeAction.Enable();
    }

    private void OnDisable()
    {
        if (_meleeAction == null) return;
        _meleeAction.performed -= OnMeleePerformed;
        _meleeAction.Disable();
        _meleeAction.Dispose();
        _meleeAction = null;
    }

    private void OnMeleePerformed(InputAction.CallbackContext context)
    {
        PerformHit();
    }

    /// <summary>Performs an area hit, optionally overriding damage and radius for the caller.</summary>
    public bool PerformHit(float damageOverride = -1f, float radiusOverride = -1f)
    {
        if (Time.time < _nextAttackTime) return false;

        float hitDamage = damageOverride > 0f ? damageOverride : damage;
        float hitRadius = radiusOverride > 0f ? radiusOverride : radius;
        Vector3 direction = transform.forward;
        if (playerControlled && Camera.main != null)
            direction = Camera.main.transform.forward;

        if (direction.sqrMagnitude < 0.001f) direction = transform.forward;
        direction.Normalize();

        Vector3 origin = transform.position + Vector3.up * verticalOffset + direction * forwardOffset;
        Collider[] hits = Physics.OverlapSphere(origin, hitRadius, targetLayers, QueryTriggerInteraction.Ignore);
        _damagedTargets.Clear();
        bool hitAny = false;

        foreach (Collider hit in hits)
        {
            if (hit == null) continue;
            Vector3 closest = hit.ClosestPoint(origin);
            Vector3 toTarget = closest - origin;
            if (toTarget.sqrMagnitude > 0.001f &&
                Vector3.Angle(direction, toTarget.normalized) > arcDegrees * 0.5f)
                continue;

            FPSEnemy enemy = hit.GetComponentInParent<FPSEnemy>();
            if (playerControlled)
            {
                if (enemy == null || enemy.IsDead || !_damagedTargets.Add(enemy.GetInstanceID())) continue;
                Vector3 normal = toTarget.sqrMagnitude > 0.001f ? -toTarget.normalized : -direction;
                enemy.TakeDamage(hitDamage, closest, normal);
                hitAny = true;
                continue;
            }

            if (enemy != null) continue;
            Burntwax.PlayerHealth burntwaxHealth = hit.GetComponentInParent<Burntwax.PlayerHealth>();
            if (burntwaxHealth != null)
            {
                if (!_damagedTargets.Add(burntwaxHealth.GetInstanceID())) continue;
                burntwaxHealth.TakeDamage(hitDamage);
                hitAny = true;
                continue;
            }

            IDamageable damageable = hit.GetComponentInParent<IDamageable>();
            Component damageComponent = damageable as Component;
            if (damageable == null || damageComponent == null || !_damagedTargets.Add(damageComponent.GetInstanceID())) continue;
            Vector3 hitNormal = toTarget.sqrMagnitude > 0.001f ? -toTarget.normalized : -direction;
            damageable.TakeDamage(hitDamage, closest, hitNormal);
            hitAny = true;
        }

        _nextAttackTime = Time.time + cooldown;
        return hitAny;
    }

    private void OnDrawGizmosSelected()
    {
        Vector3 direction = transform.forward;
        if (playerControlled && Camera.main != null) direction = Camera.main.transform.forward;
        Vector3 origin = transform.position + Vector3.up * verticalOffset + direction.normalized * forwardOffset;
        Gizmos.color = playerControlled ? Color.cyan : Color.red;
        Gizmos.DrawWireSphere(origin, radius);
        Gizmos.DrawRay(origin, direction.normalized * radius);
    }
}
