using UnityEngine;

/// <summary>
/// FPS Projectile — physical projectile with collision-based damage.
///
/// Usage:
///   Call <see cref="Spawn"/> from a weapon/attacker. If no prefab is supplied,
///   an invisible physical projectile is generated at runtime (SphereCollider + Rigidbody).
///
/// Damage model:
///   • Hits any <see cref="IDamageable"/> on the collided object.
///   • Never damages its owner (or any child of the owner).
///   • Destroys itself on impact or after <see cref="lifetime"/> seconds.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
[DisallowMultipleComponent]
public class FPSProjectile : MonoBehaviour
{
    // ── Projectile Stats ─────────────────────────────────────────────────────
    [Header("Projectile Stats")]
    [Tooltip("Damage applied to the first IDamageable hit.")]
    [SerializeField] private float damage = 20f;
    [Tooltip("Speed in meters per second (overrides any velocity set before Start).")]
    [SerializeField] private float speed = 60f;
    [Tooltip("Seconds before the projectile self-destructs without hitting anything.")]
    [SerializeField] private float lifetime = 3f;
    [Tooltip("Layers this projectile can collide with and damage.")]
    [SerializeField] private LayerMask hitMask = ~0;

    [Header("References")]
    [Tooltip("The shooter. The projectile will never damage the owner or its children.")]
    [SerializeField] private Transform owner;
    [Tooltip("Optional impact effect spawned on hit.")]
    [SerializeField] private GameObject impactEffectPrefab;
    [SerializeField] private AudioClip  impactClip;
    [SerializeField] private AudioSource audioSource;

    // ── Private ──────────────────────────────────────────────────────────────
    private Rigidbody _rb;
    private TrailRenderer _trailRenderer;
    private bool _launched;
    private bool _destroyed;

    // ── Factory ──────────────────────────────────────────────────────────────
    /// <summary>
    /// Spawns a projectile from <paramref name="origin"/> flying toward <paramref name="direction"/>.
    /// Uses <paramref name="prefab"/> when provided, otherwise builds an invisible physical projectile.
    /// </summary>
    public static FPSProjectile Spawn(
        Transform owner,
        Vector3 origin,
        Vector3 direction,
        float damage,
        float speed,
        float lifetime,
        GameObject prefab = null,
        GameObject impactFX = null,
        AudioClip  impactClip = null)
    {
        GameObject go;

        if (prefab != null)
        {
            go = (GameObject)Instantiate(prefab, origin, direction.sqrMagnitude > 0.001f ? Quaternion.LookRotation(direction.normalized) : Quaternion.identity);
        }
        else
        {
            go = BuildDefaultProjectile(origin);
            if (direction.sqrMagnitude > 0.001f)
                go.transform.rotation = Quaternion.LookRotation(direction.normalized);
        }

        go.name = "Projectile";

        FPSProjectile proj = go.GetComponent<FPSProjectile>();
        if (proj == null) proj = go.AddComponent<FPSProjectile>();
        proj.EnsureTrailRenderer();

        proj.owner     = owner;
        proj.damage    = damage;
        proj.speed     = speed;
        proj.lifetime  = lifetime;
        proj.impactEffectPrefab = impactFX;
        proj.impactClip = impactClip;

        Rigidbody rb = go.GetComponent<Rigidbody>();
        if (rb == null) rb = go.AddComponent<Rigidbody>();
        rb.useGravity = false;
        rb.isKinematic = false;
        rb.mass = 0.05f;
        rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
        rb.linearVelocity = direction.normalized * speed;
        rb.angularVelocity = Vector3.zero;

        // Ignore collision with same-faction enemies; opposite factions can fight.
        FPSEnemy shooter = owner != null ? owner.GetComponentInParent<FPSEnemy>() : null;
        if (shooter != null)
        {
            Collider[] myCols = go.GetComponentsInChildren<Collider>();
            FPSEnemy[] allEnemies = Object.FindObjectsByType<FPSEnemy>(FindObjectsSortMode.None);
            for (int i = 0; i < allEnemies.Length; i++)
            {
                if (allEnemies[i] == shooter || allEnemies[i].IsHostile != shooter.IsHostile) continue;
                Collider[] enemyCols = allEnemies[i].GetComponentsInChildren<Collider>();
                for (int m = 0; m < myCols.Length; m++)
                {
                    for (int e = 0; e < enemyCols.Length; e++)
                    {
                        Physics.IgnoreCollision(myCols[m], enemyCols[e], true);
                    }
                }
            }
        }

        if (owner != null && owner.gameObject.layer != 0)
        {
            // Ignore the owner's layer so spawn-point overlaps never self-hit
            Physics.IgnoreLayerCollision(go.layer, owner.gameObject.layer, true);
        }

        proj.Launch();
        return proj;
    }

    /// <summary>Builds a small glowing orange sphere as a default projectile visual.</summary>
    private static GameObject BuildDefaultProjectile(Vector3 origin)
    {
        GameObject go = new GameObject("Projectile");
        go.transform.position = origin;

        var col = go.AddComponent<SphereCollider>();
        col.radius = 0.08f;
        return go;
    }

    private void EnsureTrailRenderer()
    {
        if (_trailRenderer == null)
        {
            TrailRenderer[] existingTrails = GetComponentsInChildren<TrailRenderer>(true);
            for (int i = 0; i < existingTrails.Length; i++)
            {
                if (existingTrails[i].transform != transform)
                {
                    _trailRenderer = existingTrails[i];
                    break;
                }
            }
        }

        if (_trailRenderer == null)
        {
            GameObject trailObject = new GameObject("BulletTrail");
            trailObject.transform.SetParent(transform, false);
            _trailRenderer = trailObject.AddComponent<TrailRenderer>();
        }

        _trailRenderer.time = 0.18f;
        _trailRenderer.minVertexDistance = 0.015f;
        _trailRenderer.widthCurve = new AnimationCurve(
            new Keyframe(0f, 0.045f),
            new Keyframe(1f, 0.004f));
        _trailRenderer.colorGradient = CreateTrailGradient();
        if (FPSBulletTrail.SharedMaterial != null)
            _trailRenderer.sharedMaterial = FPSBulletTrail.SharedMaterial;
        _trailRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        _trailRenderer.receiveShadows = false;
        _trailRenderer.emitting = true;
        _trailRenderer.Clear();
    }

    private static Gradient CreateTrailGradient()
    {
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(1f, 0.9f, 0.35f), 0f),
                new GradientColorKey(new Color(1f, 0.24f, 0.035f), 1f)
            },
            new[]
            {
                new GradientAlphaKey(0.95f, 0f),
                new GradientAlphaKey(0.35f, 1f)
            });
        return gradient;
    }

    private void OnDestroy()
    {
        if (_trailRenderer == null || _trailRenderer.transform == transform) return;

        Transform trailTransform = _trailRenderer.transform;
        trailTransform.SetParent(null, true);
        _trailRenderer.emitting = false;
        Destroy(trailTransform.gameObject, _trailRenderer.time + 0.02f);
    }

    // ── Runtime ──────────────────────────────────────────────────────────────
    public void Launch()
    {
        if (_launched) return;
        _launched = true;
        _rb = GetComponent<Rigidbody>();
        Destroy(gameObject, lifetime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        HandleHit(collision);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_destroyed) return;
        if (other.isTrigger && other.GetComponentInParent<FPSHeadshotHitbox>() == null) return;
        if (IsOwner(other.transform) || IsFriendlyFire(other.transform)) return;
        RegisterDamage(other.transform);
    }

    private void HandleHit(Collision collision)
    {
        if (_destroyed) return;

        // Pick the first collider in the collision that isn't the owner or friendly fire
        Transform hitTransform = null;
        Vector3 hitPoint = collision.GetContact(0).point;

        for (int i = 0; i < collision.contactCount; i++)
        {
            Transform t = collision.GetContact(i).otherCollider.transform;
            if (!IsOwner(t) && !IsFriendlyFire(t))
            {
                hitTransform = t;
                hitPoint = collision.GetContact(i).point;
                break;
            }
        }

        if (hitTransform == null) return;

        Vector3 normal = (hitPoint - transform.position).normalized;
        RegisterDamage(hitTransform, hitPoint, normal);
    }

    private bool IsOwner(Transform t)
    {
        if (owner == null) return false;
        return t == owner || t.IsChildOf(owner) || owner.IsChildOf(t);
    }

    private bool IsFriendlyFire(Transform t)
    {
        if (owner == null || t == null) return false;

        // NPC shooter: prevent same-faction damage while allowing opposing NPC factions to fight.
        FPSEnemy shooter = owner.GetComponentInParent<FPSEnemy>();
        if (shooter != null)
        {
            FPSEnemy targetEnemy = t.GetComponentInParent<FPSEnemy>();
            if (targetEnemy != null && targetEnemy.IsHostile == shooter.IsHostile) return true;
        }

        // Player shooter: never damage player
        if (owner.GetComponentInParent<PlayerHealth>() != null || owner.GetComponentInParent<FPSController>() != null)
        {
            if (t.GetComponentInParent<PlayerHealth>() != null || t.GetComponentInParent<FPSController>() != null)
                return true;
        }

        return false;
    }

    private void RegisterDamage(Transform hitTransform, Vector3? hitPoint = null, Vector3? normal = null)
    {
        if (hitTransform == null) return;
        if (IsOwner(hitTransform)) return;
        if (IsFriendlyFire(hitTransform)) return;
        if (_destroyed) return;
        _destroyed = true;

        IDamageable target = hitTransform.GetComponentInParent<IDamageable>();
        Vector3 point = hitPoint ?? (hitTransform.position + transform.position) * 0.5f;
        Vector3 dir   = normal  ?? (point - transform.position).normalized;

        float finalDamage = damage;
        FPSHeadshotHitbox headshot = hitTransform.GetComponentInParent<FPSHeadshotHitbox>();
        if (headshot != null) finalDamage *= headshot.DamageMultiplier;
        else if (hitTransform.GetComponentInParent<FPSEnemy>() is FPSEnemy enemy)
            finalDamage *= enemy.GetDamageMultiplierAt(point);

        PlayerCover cover = hitTransform.GetComponentInParent<PlayerCover>();
        if (cover != null && cover.IsDuckedInCover)
        {
            finalDamage *= cover.DuckDamageMultiplier;
        }

        if (target != null)
        {
            target.TakeDamage(finalDamage, point, dir);
        }
        else
        {
            Burntwax.PlayerHealth bwPlayer = hitTransform.GetComponentInParent<Burntwax.PlayerHealth>();
            if (bwPlayer != null)
            {
                bwPlayer.TakeDamage(finalDamage);
            }
        }

        if (impactEffectPrefab != null)
        {
            GameObject fx = Instantiate(impactEffectPrefab, point, Quaternion.LookRotation(dir));
            Destroy(fx, 2f);
        }

        if (impactClip != null)
        {
            if (audioSource != null) audioSource.PlayOneShot(impactClip);
            else AudioSource.PlayClipAtPoint(impactClip, point);
        }

        Destroy(gameObject);
    }
}
