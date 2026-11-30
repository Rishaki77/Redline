using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// FPS Inventory UI — Interact Prompt (screen-centre) + Key Item list panel.
///
/// Setup:
///   1. Attach to a Canvas (Screen Space – Overlay), same Canvas as FPSHUD.
///   2. Assign the 'interactPromptRoot' panel and 'interactPromptText'.
///   3. Assign the 'inventoryPanel' root and the 'itemEntryPrefab'.
///   4. Assign 'inventory' (FPSInventory on the player).
///   5. Press [TAB] (or the Toggle Inventory input action) to open/close the panel.
///
/// Interact prompt updates automatically — wire this to FPSInteractor.inventoryUI.
/// </summary>
public class FPSInventoryUI : MonoBehaviour
{
    // ── Interact Prompt ───────────────────────────────────────────────────────
    [Header("Interact Prompt")]
    [SerializeField] private GameObject    interactPromptRoot;
    [SerializeField] private TextMeshProUGUI interactPromptText;
    [SerializeField] private TextMeshProUGUI interactKeyHint;    // shows "[E]"
    [SerializeField] private CanvasGroup   interactPromptGroup;
    [SerializeField] private float         promptFadeSpeed = 8f;

    // ── Inventory Panel ───────────────────────────────────────────────────────
    [Header("Inventory Panel")]
    [SerializeField] private GameObject inventoryPanel;
    [SerializeField] private Transform  itemListParent;
    [SerializeField] private GameObject itemEntryPrefab;   // prefab with Icon + Label + Count

    [Header("Pickup Notification")]
    [SerializeField] private GameObject          notificationRoot;
    [SerializeField] private TextMeshProUGUI     notificationText;
    [SerializeField] private float               notificationDuration = 2.5f;

    // ── References ────────────────────────────────────────────────────────────
    [Header("References")]
    [SerializeField] private FPSInventory inventory;

    // ── Private State ─────────────────────────────────────────────────────────
    private bool   _inventoryOpen;
    private float  _targetPromptAlpha;
    private Coroutine _notifRoutine;

    private readonly List<GameObject> _itemEntries = new();

    // ── Singleton ─────────────────────────────────────────────────────────────
    private static FPSInventoryUI _instance;
    public static  FPSInventoryUI Instance => _instance;

    // ── Unity Lifecycle ───────────────────────────────────────────────────────
    private void Awake()
    {
        _instance = this;
    }

    private void Start()
    {
        // Hide panels at start
        if (interactPromptRoot) interactPromptRoot.SetActive(false);
        if (inventoryPanel)     inventoryPanel.SetActive(false);
        if (notificationRoot)   notificationRoot.SetActive(false);

        // Subscribe to inventory events
        if (inventory != null)
        {
            inventory.OnItemAdded       += OnItemAdded;
            inventory.OnInventoryChanged += RefreshItemList;
        }
    }

    private void OnDestroy()
    {
        if (inventory != null)
        {
            inventory.OnItemAdded        -= OnItemAdded;
            inventory.OnInventoryChanged -= RefreshItemList;
        }
    }

    private void Update()
    {
        // Smooth prompt alpha
        if (interactPromptGroup != null)
        {
            interactPromptGroup.alpha = Mathf.Lerp(
                interactPromptGroup.alpha,
                _targetPromptAlpha,
                promptFadeSpeed * Time.deltaTime
            );
        }

        // Toggle inventory panel (TAB key as fallback — main binding via InputSystem)
        if (UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.tabKey.wasPressedThisFrame)
        {
            ToggleInventory();
        }
    }

    // ── Interact Prompt ───────────────────────────────────────────────────────
    /// <summary>Called by FPSInteractor whenever target or interaction state updates.</summary>
    public void SetInteractPrompt(IInteractable target, FPSInteractor interactor = null)
    {
        if (target == null || string.IsNullOrEmpty(target.InteractLabel))
        {
            // No target or empty label — fade out
            _targetPromptAlpha = 0f;
            if (interactPromptRoot) interactPromptRoot.SetActive(false);
            return;
        }

        // Show prompt
        if (interactPromptRoot) interactPromptRoot.SetActive(true);

        bool canInteract = target.CanInteract(interactor);
        _targetPromptAlpha = 1f;

        if (interactPromptText)
            interactPromptText.text = target.InteractLabel;

        if (interactKeyHint)
        {
            if (canInteract)
            {
                interactKeyHint.text  = "[E]";
                interactKeyHint.color = Color.white;
            }
            else
            {
                string labelLower = target.InteractLabel.ToLower();
                if (labelLower.Contains("searched") || labelLower.Contains("empty") || labelLower.Contains("corpse"))
                {
                    interactKeyHint.text  = "[EMPTY]";
                    interactKeyHint.color = new Color(0.7f, 0.7f, 0.7f);
                }
                else
                {
                    interactKeyHint.text  = "[LOCKED]";
                    interactKeyHint.color = new Color(1f, 0.4f, 0.4f);
                }
            }
        }

        if (interactPromptText)
            interactPromptText.color = canInteract ? Color.white : new Color(0.75f, 0.75f, 0.75f);
    }

    // ── Inventory Panel ───────────────────────────────────────────────────────
    public void ToggleInventory()
    {
        _inventoryOpen = !_inventoryOpen;
        if (inventoryPanel)
        {
            inventoryPanel.SetActive(_inventoryOpen);
            if (_inventoryOpen) RefreshItemList();
        }

        // Lock/unlock cursor
        Cursor.lockState = _inventoryOpen ? CursorLockMode.None  : CursorLockMode.Locked;
        Cursor.visible   = _inventoryOpen;
    }

    private void RefreshItemList()
    {
        if (!_inventoryOpen) return;
        if (itemListParent == null || itemEntryPrefab == null) return;

        // Clear old entries
        foreach (var e in _itemEntries) Destroy(e);
        _itemEntries.Clear();

        if (inventory == null) return;

        foreach (var item in inventory.Items)
        {
            GameObject entry = Instantiate(itemEntryPrefab, itemListParent);
            _itemEntries.Add(entry);

            // Try to fill common UI child elements
            TextMeshProUGUI[] texts = entry.GetComponentsInChildren<TextMeshProUGUI>();
            if (texts.Length >= 1) texts[0].text = item.displayName;
            if (texts.Length >= 2) texts[1].text = $"x{item.quantity}";

            Image[] images = entry.GetComponentsInChildren<Image>();
            // First Image is usually the slot background; second is the icon
            if (item.icon != null && images.Length >= 2)
                images[1].sprite = item.icon;
        }
    }

    // ── Pickup Notification ───────────────────────────────────────────────────
    private void OnItemAdded(FPSInventory.InventoryItem item)
    {
        ShowNotification($"Picked up: {item.displayName}");
    }

    public void ShowNotification(string message)
    {
        if (notificationRoot == null || notificationText == null) return;

        if (_notifRoutine != null) StopCoroutine(_notifRoutine);
        _notifRoutine = StartCoroutine(NotificationRoutine(message));
    }

    private IEnumerator NotificationRoutine(string message)
    {
        notificationText.text = message;
        notificationRoot.SetActive(true);

        CanvasGroup cg = notificationRoot.GetComponent<CanvasGroup>();
        if (cg) cg.alpha = 1f;

        yield return new WaitForSeconds(notificationDuration * 0.7f);

        // Fade out
        float elapsed = 0f;
        float fade    = notificationDuration * 0.3f;
        while (elapsed < fade)
        {
            elapsed += Time.deltaTime;
            if (cg) cg.alpha = 1f - (elapsed / fade);
            yield return null;
        }

        notificationRoot.SetActive(false);
    }
}
