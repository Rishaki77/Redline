using UnityEngine;

/// <summary>
/// Ammo Pickup — attach to a world GameObject.
/// Adds ammo to the player's current weapon via FPSWeapon.AddAmmo().
///
/// Setup:
///   1. Attach to the ammo prop in the scene.
///   2. Set 'ammoAmount' to how many rounds to give.
///   3. Optionally set 'specificWeaponName' to only work with a certain gun.
/// </summary>
public class PickupAmmo : MonoBehaviour, IInteractable
{
    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Ammo Pickup")]
    [SerializeField] private int    ammoAmount         = 30;
    [SerializeField] private string displayName        = "Ammo";
    [Tooltip("Leave blank to give ammo to any weapon.")]
    [SerializeField] private string specificWeaponName = "";
    [SerializeField] private bool   destroyOnPickup    = true;

    [Header("World Label")]
    [SerializeField] private WorldLabel worldLabel;

    // ── IInteractable ─────────────────────────────────────────────────────────
    public string InteractLabel => $"Pick up {displayName} (+{ammoAmount})";

    public bool CanInteract(FPSInteractor interactor)
    {
        if (interactor == null) return true;
        FPSWeaponManager wm = interactor.GetComponent<FPSWeaponManager>();
        if (wm == null || wm.CurrentWeapon == null) return false;

        // If restricted to a specific weapon name, check it
        if (!string.IsNullOrEmpty(specificWeaponName))
            return wm.CurrentWeapon.WeaponName == specificWeaponName;

        return true;
    }

    public void Interact(FPSInteractor interactor)
    {
        FPSWeaponManager wm = interactor.GetComponent<FPSWeaponManager>();
        if (wm == null || wm.CurrentWeapon == null) return;

        if (!string.IsNullOrEmpty(specificWeaponName) &&
            wm.CurrentWeapon.WeaponName != specificWeaponName)
            return;

        wm.CurrentWeapon.AddAmmo(ammoAmount);
        Debug.Log($"[PickupAmmo] Added {ammoAmount} rounds to {wm.CurrentWeapon.WeaponName}.");

        if (destroyOnPickup)
            Destroy(gameObject);
    }

    // ── Unity Lifecycle ───────────────────────────────────────────────────────
    private void Start()
    {
        if (worldLabel == null)
            worldLabel = GetComponentInChildren<WorldLabel>();

        if (worldLabel != null)
            worldLabel.SetLabel(displayName);
    }
}
