using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// FPS Interactor — attaches to the Player root. Uses FPSController when present,
/// or a configured/child camera for other player controller systems.
///
/// Setup:
///   1. Add to the same GameObject as FPSController.
///   2. Assign your InputSystem_Actions asset to 'inputActions'.
///   3. Optionally tweak interactRange and interactLayers.
///   4. Wire up FPSInventoryUI reference so the prompt text updates.
/// </summary>
public class FPSInteractor : MonoBehaviour
{
    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("Interaction")]
    [SerializeField] private float     interactRange  = 3f;
    [SerializeField] private LayerMask interactLayers = ~0;  // everything by default

    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;

    [Header("References")]
    [SerializeField] private FPSInventoryUI inventoryUI;   // assign in Inspector
    [SerializeField] private Camera interactionCamera;

    // ── Private ───────────────────────────────────────────────────────────────
    private FPSController  _controller;
    private InputAction    _interactAction;
    private IInteractable  _currentTarget;
    private bool           _interactConsumed;
    private string         _lastPromptLabel;
    private bool           _lastCanInteract;

    // ── Public ────────────────────────────────────────────────────────────────
    /// <summary>Currently focused interactable (null if none in range).</summary>
    public IInteractable CurrentTarget => _currentTarget;

    /// <summary>Reference to FPSController so pickups can access the player.</summary>
    public FPSController Controller => _controller;

    // ── Unity Lifecycle ───────────────────────────────────────────────────────
    private void Awake()
    {
        _controller = GetComponent<FPSController>();
        if (interactionCamera == null && _controller != null)
            interactionCamera = _controller.PlayerCamera;
        if (interactionCamera == null)
            interactionCamera = GetComponentInChildren<Camera>();
        if (interactionCamera == null)
            interactionCamera = Camera.main;

        if (inputActions != null)
        {
            var map = inputActions.FindActionMap("Player", throwIfNotFound: false);
            _interactAction = map?.FindAction("Interact", throwIfNotFound: false);
        }
    }

    private void OnEnable()
    {
        if (_interactAction != null)
        {
            _interactAction.Enable();
            _interactAction.performed += OnInteract;
        }
    }

    private void OnDisable()
    {
        if (_interactAction != null)
        {
            _interactAction.performed -= OnInteract;
            _interactAction.Disable();
        }
    }

    private void Update()
    {
        ScanForInteractable();

        // Keep the legacy [E] interaction usable when no InputActionAsset is assigned.
        if (_interactAction == null && Keyboard.current != null && Keyboard.current.eKey.wasPressedThisFrame)
            _interactConsumed = true;

        if (_interactConsumed)
        {
            TryInteract();
            _interactConsumed = false;
        }
    }

    // ── Input Callback ────────────────────────────────────────────────────────
    private void OnInteract(InputAction.CallbackContext ctx) => _interactConsumed = true;

    // ── Scan ──────────────────────────────────────────────────────────────────
    private void ScanForInteractable()
    {
        Camera cam = interactionCamera;
        if (cam == null) return;
        Ray    ray = new Ray(cam.transform.position, cam.transform.forward);

        IInteractable found = null;

        if (Physics.Raycast(ray, out RaycastHit hit, interactRange, interactLayers))
        {
            found = hit.collider.GetComponentInParent<IInteractable>();
        }

        bool targetChanged = (found != _currentTarget);
        _currentTarget = found;

        if (_currentTarget != null)
        {
            string currentLabel = _currentTarget.InteractLabel;
            bool canInteract = _currentTarget.CanInteract(this);

            if (targetChanged || currentLabel != _lastPromptLabel || canInteract != _lastCanInteract)
            {
                _lastPromptLabel = currentLabel;
                _lastCanInteract = canInteract;
                inventoryUI?.SetInteractPrompt(_currentTarget, this);
            }
        }
        else if (targetChanged)
        {
            _lastPromptLabel = null;
            _lastCanInteract = false;
            inventoryUI?.SetInteractPrompt(null, this);
        }
    }

    // ── Interact ──────────────────────────────────────────────────────────────
    private void TryInteract()
    {
        if (_currentTarget == null) return;
        if (!_currentTarget.CanInteract(this)) return;

        _currentTarget.Interact(this);

        // Immediately refresh prompt UI after interaction so state changes reflect instantly
        RefreshPrompt();
    }

    /// <summary>Forces an immediate update of the interaction prompt UI for the current target.</summary>
    public void RefreshPrompt()
    {
        if (_currentTarget != null)
        {
            _lastPromptLabel = _currentTarget.InteractLabel;
            _lastCanInteract = _currentTarget.CanInteract(this);
            inventoryUI?.SetInteractPrompt(_currentTarget, this);
        }
        else
        {
            _lastPromptLabel = null;
            _lastCanInteract = false;
            inventoryUI?.SetInteractPrompt(null, this);
        }
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Camera cam = interactionCamera != null ? interactionCamera : GetComponentInChildren<Camera>();

        if (cam == null) return;

        Gizmos.color = _currentTarget != null ? Color.green : new Color(1f, 0.92f, 0.016f, 0.5f);
        Gizmos.DrawRay(cam.transform.position, cam.transform.forward * interactRange);
    }
#endif
}
