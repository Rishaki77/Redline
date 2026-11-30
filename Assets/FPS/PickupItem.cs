using UnityEngine;

/// <summary>
/// Generic Item Pickup — attach to a world GameObject.
/// Adds a key/quest item to FPSInventory when the player interacts.
///
/// Setup:
///   1. Attach to any prop in the scene.
///   2. Set itemId (unique string), displayName, and optional icon.
///   3. Optionally assign a WorldLabel child.
/// </summary>
public class PickupItem : MonoBehaviour, IInteractable
{
    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Item Data")]
    [SerializeField] private string itemId      = "key_01";
    [SerializeField] private string displayName = "Key";
    [SerializeField] private Sprite icon;
    [SerializeField] private int    quantity     = 1;
    [SerializeField] private bool   destroyOnPickup = true;

    [Header("World Label")]
    [SerializeField] private WorldLabel worldLabel;

    // ── IInteractable ─────────────────────────────────────────────────────────
    public string InteractLabel => $"Pick up {displayName}";

    public bool CanInteract(FPSInteractor interactor) => true;

    public void Interact(FPSInteractor interactor)
    {
        FPSInventory inventory = interactor.GetComponent<FPSInventory>();
        if (inventory == null)
        {
            Debug.LogWarning("[PickupItem] FPSInventory not found on player.", this);
            return;
        }

        inventory.AddItem(itemId, displayName, icon, quantity);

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
