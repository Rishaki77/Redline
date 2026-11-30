using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Interactable Door or Lever — toggles open/closed state on interaction.
/// Can optionally require a key item from FPSInventory to unlock.
///
/// Setup:
///   1. Attach to a door/lever prop.
///   2. Assign an Animator with "Open" and "Close" (or "Toggle") triggers.
///   3. Optionally set 'requiredItemId' to lock the door behind an item check.
///   4. Wire OnOpened / OnClosed Unity Events to any additional logic.
/// </summary>
public class InteractableDoor : MonoBehaviour, IInteractable
{
    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Door Settings")]
    [SerializeField] private string displayName    = "Door";
    [SerializeField] private bool   isOpen         = false;
    [SerializeField] private bool   canToggle      = true;   // false = one-way open only
    [SerializeField] private bool   consumeKeyItem = false;  // remove key after use?

    [Header("Lock")]
    [Tooltip("Leave blank for no lock. Set to an itemId from FPSInventory to require a key.")]
    [SerializeField] private string requiredItemId   = "";
    [SerializeField] private string requiredItemName = "Key";  // shown in prompt

    [Header("Animator")]
    [SerializeField] private Animator doorAnimator;
    [SerializeField] private string   openTrigger   = "Open";
    [SerializeField] private string   closeTrigger  = "Close";

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip   openClip;
    [SerializeField] private AudioClip   closeClip;
    [SerializeField] private AudioClip   lockedClip;

    [Header("Events")]
    public UnityEvent OnOpened;
    public UnityEvent OnClosed;
    public UnityEvent OnLockedAttempt;

    [Header("World Label")]
    [SerializeField] private WorldLabel worldLabel;

    // ── IInteractable ─────────────────────────────────────────────────────────
    public string InteractLabel
    {
        get
        {
            bool locked = IsLocked();
            if (locked) return $"Unlock {displayName} (needs {requiredItemName})";
            return isOpen ? $"Close {displayName}" : $"Open {displayName}";
        }
    }

    public bool CanInteract(FPSInteractor interactor) => true;  // always show prompt

    public void Interact(FPSInteractor interactor)
    {
        if (IsLocked())
        {
            // Check if player has the key
            FPSInventory inv = interactor.GetComponent<FPSInventory>();
            if (inv == null || !inv.HasItem(requiredItemId))
            {
                PlaySound(lockedClip);
                OnLockedAttempt?.Invoke();
                Debug.Log($"[InteractableDoor] Locked. Need: {requiredItemId}");
                return;
            }

            // Consume key if configured
            if (consumeKeyItem)
                inv.RemoveItem(requiredItemId);

            // Door is now unlocked for this interaction — clear requirement
            requiredItemId = "";
        }

        Toggle();
    }

    [Header("Procedural Motion Fallback (if no Animator)")]
    [SerializeField] private bool    proceduralMotion = true;
    [SerializeField] private Vector3 openEulerOffset  = new Vector3(0f, 90f, 0f);
    [SerializeField] private float   motionSpeed      = 4f;

    private Quaternion _closedRotation;
    private Quaternion _openRotation;
    private Quaternion _targetRotation;

    // ── Private ───────────────────────────────────────────────────────────────
    private bool IsLocked() => !string.IsNullOrEmpty(requiredItemId);

    private void Toggle()
    {
        if (!canToggle && isOpen) return;  // one-way door already open

        isOpen = !isOpen;
        _targetRotation = isOpen ? _openRotation : _closedRotation;

        if (doorAnimator != null)
            doorAnimator.SetTrigger(isOpen ? openTrigger : closeTrigger);

        PlaySound(isOpen ? openClip : closeClip);

        if (isOpen) OnOpened?.Invoke();
        else        OnClosed?.Invoke();

        // Refresh world label
        if (worldLabel != null)
            worldLabel.SetLabel(displayName);
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    // ── Unity Lifecycle ───────────────────────────────────────────────────────
    private void Awake()
    {
        _closedRotation = transform.localRotation;
        _openRotation   = _closedRotation * Quaternion.Euler(openEulerOffset);
        _targetRotation = isOpen ? _openRotation : _closedRotation;
    }

    private void Start()
    {
        if (worldLabel == null)
            worldLabel = GetComponentInChildren<WorldLabel>();

        if (worldLabel != null)
            worldLabel.SetLabel(displayName);
    }

    private void Update()
    {
        if (doorAnimator == null && proceduralMotion)
        {
            transform.localRotation = Quaternion.Slerp(transform.localRotation, _targetRotation, Time.deltaTime * motionSpeed);
        }
    }
}
