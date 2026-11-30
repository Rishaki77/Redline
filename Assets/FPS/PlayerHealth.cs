using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Player Health — implements <see cref="IDamageable"/> for the player.
///
/// Handles:
///   • HP tracking (maxHealth, currentHealth)
///   • Contact damage when colliding with a live FPSEnemy (throttled per enemy)
///   • Optional delayed health regeneration
///   • Death handling (disables controller/weapon/interactor)
///   • Events consumed by FPSHUD (damage flash, HP bar, death overlay)
/// </summary>
[DisallowMultipleComponent]
public class PlayerHealth : MonoBehaviour, IDamageable
{
    // ── Health ───────────────────────────────────────────────────────────────
    [Header("Health")]
    [Tooltip("Maximum hit points.")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    [Header("Regeneration")]
    [Tooltip("Enable delayed auto-regen.")]
    [SerializeField] private bool enableRegen = true;
    [Tooltip("Seconds after taking damage before regen starts.")]
    [SerializeField] private float regenDelay = 4f;
    [Tooltip("Hit points regenerated per second after the delay.")]
    [SerializeField] private float regenRate = 8f;

    [Header("Contact Damage")]
    [Tooltip("Enable taking damage when physically colliding with a live enemy.")]
    [SerializeField] private bool enableContactDamage = true;
    [Tooltip("Damage applied per contact tick with an enemy.")]
    [SerializeField] private float contactDamage = 15f;
    [Tooltip("Minimum seconds between contact damage ticks for the same enemy.")]
    [SerializeField] private float contactCooldown = 0.8f;

    [Header("Death")]
    [Tooltip("Disable player controller, weapon and interactor on death.")]
    [SerializeField] private bool disableControlsOnDeath = true;

    // ── Events ───────────────────────────────────────────────────────────────
    public UnityEvent OnDamaged;
    public UnityEvent<float> OnHealthChanged;   // current health
    public UnityEvent OnDeath;

    // ── Private State ────────────────────────────────────────────────────────
    private float _lastDamageTime = -999f;
    private bool _isDead;
    private readonly Dictionary<FPSEnemy, float> _contactCooldowns = new();

    // ── Public Properties ────────────────────────────────────────────────────
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool  IsDead => _isDead;
    public float HealthFraction => maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;

    // ── Unity Lifecycle ──────────────────────────────────────────────────────
    private void Awake()
    {
        currentHealth = maxHealth;
    }

    private void Update()
    {
        if (_isDead) return;

        // Delayed regen
        if (enableRegen && currentHealth < maxHealth && Time.time - _lastDamageTime >= regenDelay)
        {
            currentHealth = Mathf.Min(maxHealth, currentHealth + regenRate * Time.deltaTime);
            OnHealthChanged?.Invoke(currentHealth);
        }
    }

    // ── IDamageable ──────────────────────────────────────────────────────────
    public void TakeDamage(float damage, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (_isDead || damage <= 0f) return;

        currentHealth = Mathf.Max(0f, currentHealth - damage);
        _lastDamageTime = Time.time;

        OnDamaged?.Invoke();
        OnHealthChanged?.Invoke(currentHealth);

        Debug.Log($"[PlayerHealth] took {damage:F0} damage. HP: {currentHealth:F0}/{maxHealth:F0}");

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    // ── Contact Damage (collision with live enemies) ─────────────────────────
    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        if (_isDead || !enableContactDamage) return;

        FPSEnemy enemy = hit.collider.GetComponentInParent<FPSEnemy>();
        if (enemy == null || enemy.IsDead) return;

        float now = Time.time;
        if (_contactCooldowns.TryGetValue(enemy, out float lastHit) && now - lastHit < contactCooldown)
            return;

        _contactCooldowns[enemy] = now;

        Vector3 hitPoint = hit.point;
        Vector3 normal   = hit.normal;
        TakeDamage(contactDamage, hitPoint, normal);
    }

    // ── Death ────────────────────────────────────────────────────────────────
    private void Die()
    {
        if (_isDead) return;
        _isDead = true;

        Debug.Log("[PlayerHealth] Player died.");
        OnDeath?.Invoke();

        if (!disableControlsOnDeath) return;

        // Stop the player from acting
        var cc = GetComponent<CharacterController>();
        if (cc != null) cc.enabled = false;

        var ctrl = GetComponent<FPSController>();
        if (ctrl != null) ctrl.enabled = false;

        var wm = GetComponent<FPSWeaponManager>();
        if (wm != null)
        {
            if (wm.CurrentWeapon != null) wm.CurrentWeapon.enabled = false;
            wm.enabled = false;
        }

        var interactor = GetComponent<FPSInteractor>();
        if (interactor != null) interactor.enabled = false;

        // Free the cursor so the player can see / interact with menus
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible   = true;
    }

    // ── Public API ───────────────────────────────────────────────────────────
    public void Heal(float amount)
    {
        if (_isDead) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        OnHealthChanged?.Invoke(currentHealth);
    }

    public void SetHealth(float value)
    {
        currentHealth = Mathf.Clamp(value, 0f, maxHealth);
        OnHealthChanged?.Invoke(currentHealth);
        if (currentHealth <= 0f && !_isDead) Die();
    }

    // ── Cleanup ──────────────────────────────────────────────────────────────
    private void OnDestroy()
    {
        OnDamaged?.RemoveAllListeners();
        OnHealthChanged?.RemoveAllListeners();
        OnDeath?.RemoveAllListeners();
    }
}
