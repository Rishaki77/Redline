using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// FPS Inventory — stores generic key/quest items collected by the player.
///
/// Setup:
///   1. Add to the same GameObject as FPSController.
///   2. Listen to OnItemAdded / OnInventoryChanged events for UI updates.
/// </summary>
public class FPSInventory : MonoBehaviour
{
    // ── Data ──────────────────────────────────────────────────────────────────
    [System.Serializable]
    public class InventoryItem
    {
        public string itemId;
        public string displayName;
        public Sprite icon;
        public int    quantity;
    }

    // ── Events ────────────────────────────────────────────────────────────────
    public event System.Action<InventoryItem> OnItemAdded;
    public event System.Action                OnInventoryChanged;

    // ── Private State ─────────────────────────────────────────────────────────
    private readonly List<InventoryItem> _items = new();

    // ── Singleton ─────────────────────────────────────────────────────────────
    private static FPSInventory _instance;
    public static  FPSInventory Instance => _instance;

    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
    }

    // ── Public API ────────────────────────────────────────────────────────────
    /// <summary>All items currently in the inventory (read-only view).</summary>
    public IReadOnlyList<InventoryItem> Items => _items;

    /// <summary>
    /// Add or stack an item. If an item with the same itemId already exists,
    /// its quantity is increased by 'quantity'.
    /// </summary>
    public void AddItem(string itemId, string displayName, Sprite icon = null, int quantity = 1)
    {
        InventoryItem existing = _items.Find(i => i.itemId == itemId);
        if (existing != null)
        {
            existing.quantity += quantity;
        }
        else
        {
            existing = new InventoryItem
            {
                itemId      = itemId,
                displayName = displayName,
                icon        = icon,
                quantity    = quantity
            };
            _items.Add(existing);
        }

        OnItemAdded?.Invoke(existing);
        OnInventoryChanged?.Invoke();

        Debug.Log($"[FPSInventory] Picked up: {displayName} x{quantity}  (total: {existing.quantity})");
    }

    /// <summary>Remove 'quantity' of the given itemId. Returns true if successful.</summary>
    public bool RemoveItem(string itemId, int quantity = 1)
    {
        InventoryItem item = _items.Find(i => i.itemId == itemId);
        if (item == null || item.quantity < quantity) return false;

        item.quantity -= quantity;
        if (item.quantity <= 0) _items.Remove(item);

        OnInventoryChanged?.Invoke();
        return true;
    }

    /// <summary>Returns true if the player has at least 'quantity' of the given itemId.</summary>
    public bool HasItem(string itemId, int quantity = 1)
    {
        InventoryItem item = _items.Find(i => i.itemId == itemId);
        return item != null && item.quantity >= quantity;
    }

    /// <summary>Total count of a given item.</summary>
    public int GetCount(string itemId)
    {
        InventoryItem item = _items.Find(i => i.itemId == itemId);
        return item?.quantity ?? 0;
    }
}
