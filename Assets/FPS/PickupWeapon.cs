using UnityEngine;

/// <summary>
/// Weapon Pickup — attach to a world GameObject (with a Collider).
/// When the player interacts, the weapon prefab is added to FPSWeaponManager.
///
/// Setup:
///   1. Attach to the pickup prop in the scene.
///   2. Assign 'weaponPrefab' (same prefab used in FPSWeaponManager).
///   3. Assign a Collider (set as Trigger or solid — both work).
///   4. Optionally assign a WorldLabel child (auto-found if present).
/// </summary>
public class PickupWeapon : MonoBehaviour, IInteractable
{
    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Weapon Pickup")]
    [SerializeField] private GameObject weaponPrefab;
    [SerializeField] private string     displayName  = "Weapon";
    [SerializeField] private bool       destroyOnPickup = true;

    [Header("World Label")]
    [SerializeField] private WorldLabel worldLabel;

    // ── IInteractable ─────────────────────────────────────────────────────────
    public string InteractLabel => $"Pick up {displayName}";

    public bool CanInteract(FPSInteractor interactor) => weaponPrefab != null;

    public void Interact(FPSInteractor interactor)
    {
        FPSWeaponManager weaponManager = interactor.GetComponent<FPSWeaponManager>();
        if (weaponManager == null)
        {
            Debug.LogWarning("[PickupWeapon] FPSWeaponManager not found on player.", this);
            return;
        }

        FPSWeapon added = weaponManager.AddWeaponPrefab(weaponPrefab, switchToNew: true);
        if (added == null) return;

        Debug.Log($"[PickupWeapon] Player picked up: {displayName}");

        if (destroyOnPickup)
            Destroy(gameObject);
    }

    // ── Unity Lifecycle ───────────────────────────────────────────────────────
    private void Start()
    {
        // Auto-find WorldLabel child if not assigned
        if (worldLabel == null)
            worldLabel = GetComponentInChildren<WorldLabel>();

        if (worldLabel != null)
            worldLabel.SetLabel(displayName);
    }
}
