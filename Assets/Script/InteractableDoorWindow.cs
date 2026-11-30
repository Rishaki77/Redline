using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Versatile Interactable Door / Window system for Unity.
/// Supports both:
///  1. Hinge / Swing Rotation (smooth rotation)
///  2. Slide / Linear Motion (sliding doors, sliding windows, sash windows)
///
/// Features:
///  - Smooth Kinematic (Lerp/Curve) rotation and sliding motion.
///  - Custom Pivot support (pivot around edge or parent anchor).
///  - Smart Swing (opens away from player position).
///  - Lock & Key system (compatible with FPSInventory if present).
///  - Audio effects & UnityEvents.
///  - Implements IInteractable for FPSInteractor, plus standalone Interact() for any raycast.
///  - Visual Editor Gizmos in Scene view.
/// </summary>
[SelectionBase]
[DisallowMultipleComponent]
public class InteractableDoorWindow : MonoBehaviour, IInteractable
{
    public enum MovementType
    {
        HingeRotation,  // Swings/rotates around a hinge (swing door, casement window, trapdoor)
        SlideLinear     // Slides linearly along an axis (sliding door, sliding window, sash window)
    }

    public enum MotionAxis
    {
        X,
        Y,
        Z
    }

    // ── Inspector Settings ───────────────────────────────────────────────────
    [Header("Identity & Mode")]
    [Tooltip("Display name shown on UI prompts (e.g. 'Door', 'Window', 'Cabinet').")]
    [SerializeField] private string objectName = "Window";

    [Tooltip("Hinge (swing rotation) or Slide (linear movement).")]
    [SerializeField] private MovementType movementType = MovementType.HingeRotation;

    [Tooltip("Current open/closed state.")]
    [SerializeField] private bool isOpen = false;

    [Tooltip("Can this object be toggled back and forth? (False = one-time trigger).")]
    [SerializeField] private bool canToggle = true;

    [Header("Motion Configuration")]
    [Tooltip("Axis of rotation (for Hinge) or movement (for Slide).")]
    [SerializeField] private MotionAxis motionAxis = MotionAxis.Y;

    [Tooltip("Rotation angle in degrees when open (e.g. 90 or -90). Only used for Hinge.")]
    [SerializeField] private float openAngle = 90f;

    [Tooltip("Distance in units/meters when open. Only used for Slide.")]
    [SerializeField] private float slideDistance = 1.5f;

    [Tooltip("Duration of open/close animation in seconds.")]
    [SerializeField] private float animationDuration = 0.8f;

    [Tooltip("Easing curve for opening and closing.")]
    [SerializeField] private AnimationCurve movementCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Tooltip("Optional pivot transform. If assigned, rotation pivots around this transform. If null, uses own transform.")]
    [SerializeField] private Transform pivotTransform;

    [Tooltip("When opened by player, should it dynamically swing away from player? (Hinge only).")]
    [SerializeField] private bool swingAwayFromPlayer = false;

    [Header("Lock System")]
    [SerializeField] private bool isLocked = false;
    [Tooltip("Optional itemId required from FPSInventory. Leave empty for keyless lock.")]
    [SerializeField] private string requiredItemId = "";
    [Tooltip("Display name of required key (e.g., 'Brass Key').")]
    [SerializeField] private string requiredItemName = "Key";
    [SerializeField] private bool consumeKey = false;

    [Header("Auto Close")]
    [SerializeField] private bool autoClose = false;
    [SerializeField] private float autoCloseDelay = 5f;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip openClip;
    [SerializeField] private AudioClip closeClip;
    [SerializeField] private AudioClip lockedClip;
    [SerializeField] private AudioClip unlockClip;

    [Header("Events")]
    public UnityEvent OnOpened;
    public UnityEvent OnClosed;
    public UnityEvent OnLockedAttempt;
    public UnityEvent OnUnlocked;

    // ── Internal State ────────────────────────────────────────────────────────
    private Vector3 _initialLocalPos;
    private Quaternion _initialLocalRot;
    private Transform _targetTransform;
    private Coroutine _motionCoroutine;
    private Coroutine _autoCloseCoroutine;
    private float _currentMotionProgress = 0f; // 0 = closed, 1 = open
    private float _activeOpenAngle;

    // ── Public Properties ─────────────────────────────────────────────────────
    public bool IsOpen => isOpen;
    public bool IsLocked => isLocked;
    public string ObjectName => objectName;

    // ── Unity Lifecycle ───────────────────────────────────────────────────────
    private void Awake()
    {
        _targetTransform = pivotTransform != null ? pivotTransform : transform;
        _initialLocalPos = _targetTransform.localPosition;
        _initialLocalRot = _targetTransform.localRotation;
        _activeOpenAngle = openAngle;

        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();

        // Apply starting state
        _currentMotionProgress = isOpen ? 1f : 0f;
        ApplyProgress(_currentMotionProgress);
    }

    // ── IInteractable Implementation (Compatible with FPSInteractor) ──────────
    public string InteractLabel
    {
        get
        {
            if (isLocked)
            {
                return string.IsNullOrEmpty(requiredItemId)
                    ? $"{objectName} (Locked)"
                    : $"Unlock {objectName} (Requires {requiredItemName})";
            }
            return isOpen ? $"Close {objectName}" : $"Open {objectName}";
        }
    }

    public bool CanInteract(FPSInteractor interactor) => true;

    public void Interact(FPSInteractor interactor)
    {
        if (isLocked)
        {
            if (!string.IsNullOrEmpty(requiredItemId) && interactor != null)
            {
                FPSInventory inv = interactor.GetComponent<FPSInventory>();
                if (inv != null && inv.HasItem(requiredItemId))
                {
                    if (consumeKey) inv.RemoveItem(requiredItemId);
                    Unlock();
                    return;
                }
            }

            PlaySound(lockedClip);
            OnLockedAttempt?.Invoke();
            return;
        }

        Vector3? playerPos = interactor != null ? interactor.transform.position : (Vector3?)null;
        Toggle(playerPos);
    }

    // ── Standalone Interaction Methods ────────────────────────────────────────
    /// <summary>Standalone interact without interactor parameter (e.g. from Raycast or triggers).</summary>
    public void Interact() => Interact((Vector3?)null);

    /// <summary>Standalone interact with player transform (for swing-away calculation).</summary>
    public void Interact(Transform player) => Interact(player != null ? player.position : (Vector3?)null);

    public void Interact(Vector3? playerPosition)
    {
        if (isLocked)
        {
            PlaySound(lockedClip);
            OnLockedAttempt?.Invoke();
            return;
        }

        Toggle(playerPosition);
    }

    public void Toggle(Vector3? playerPosition = null)
    {
        if (!canToggle && isOpen) return; // One-way object already open

        if (isOpen)
            Close();
        else
            Open(playerPosition);
    }

    public void Open(Vector3? playerPosition = null)
    {
        if (isOpen && _currentMotionProgress >= 0.99f) return;

        // Calculate dynamic swing away from player
        if (movementType == MovementType.HingeRotation && swingAwayFromPlayer && playerPosition.HasValue)
        {
            Vector3 forward = transform.forward;
            Vector3 toPlayer = (playerPosition.Value - transform.position).normalized;
            float dot = Vector3.Dot(forward, toPlayer);
            _activeOpenAngle = dot > 0f ? -Mathf.Abs(openAngle) : Mathf.Abs(openAngle);
        }
        else
        {
            _activeOpenAngle = openAngle;
        }

        StartMotion(true);
        PlaySound(openClip);
    }

    public void Close()
    {
        if (!isOpen && _currentMotionProgress <= 0.01f) return;

        StartMotion(false);
        PlaySound(closeClip);
    }

    public void Unlock()
    {
        isLocked = false;
        PlaySound(unlockClip);
        OnUnlocked?.Invoke();
    }

    public void Lock()
    {
        isLocked = true;
    }

    public void SetLocked(bool locked)
    {
        if (locked) Lock();
        else Unlock();
    }

    // ── Motion Execution ──────────────────────────────────────────────────────
    private void StartMotion(bool targetOpen)
    {
        isOpen = targetOpen;

        if (_motionCoroutine != null)
            StopCoroutine(_motionCoroutine);

        _motionCoroutine = StartCoroutine(AnimateMotion(targetOpen));
    }

    private IEnumerator AnimateMotion(bool targetOpen)
    {
        float startProgress = _currentMotionProgress;
        float endProgress = targetOpen ? 1f : 0f;
        float duration = Mathf.Max(0.01f, animationDuration);

        float travelDistance = Mathf.Abs(endProgress - startProgress);
        float adjustedDuration = duration * Mathf.Max(0.05f, travelDistance);
        float elapsed = 0f;

        while (elapsed < adjustedDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / adjustedDuration);
            float currentT = Mathf.Lerp(startProgress, endProgress, t);

            float curveT = movementCurve != null ? movementCurve.Evaluate(currentT) : currentT;
            _currentMotionProgress = currentT;

            ApplyProgress(curveT);
            yield return null;
        }

        _currentMotionProgress = endProgress;
        ApplyProgress(endProgress);
        _motionCoroutine = null;

        OnMotionComplete(targetOpen);
    }

    private void ApplyProgress(float t)
    {
        Vector3 axisVector = GetAxisVector(motionAxis);

        if (movementType == MovementType.HingeRotation)
        {
            Quaternion targetRot = _initialLocalRot * Quaternion.AngleAxis(_activeOpenAngle * t, axisVector);
            _targetTransform.localRotation = targetRot;
        }
        else // SlideLinear
        {
            Vector3 targetPos = _initialLocalPos + axisVector * (slideDistance * t);
            _targetTransform.localPosition = targetPos;
        }
    }

    private void OnMotionComplete(bool opened)
    {
        if (opened)
        {
            OnOpened?.Invoke();

            if (autoClose)
            {
                if (_autoCloseCoroutine != null) StopCoroutine(_autoCloseCoroutine);
                _autoCloseCoroutine = StartCoroutine(AutoCloseRoutine());
            }
        }
        else
        {
            OnClosed?.Invoke();

            if (_autoCloseCoroutine != null)
            {
                StopCoroutine(_autoCloseCoroutine);
                _autoCloseCoroutine = null;
            }
        }
    }

    private IEnumerator AutoCloseRoutine()
    {
        yield return new WaitForSeconds(autoCloseDelay);
        if (isOpen)
        {
            Close();
        }
        _autoCloseCoroutine = null;
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private Vector3 GetAxisVector(MotionAxis axis)
    {
        switch (axis)
        {
            case MotionAxis.X: return Vector3.right;
            case MotionAxis.Y: return Vector3.up;
            case MotionAxis.Z: return Vector3.forward;
            default: return Vector3.up;
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource != null && clip != null)
            audioSource.PlayOneShot(clip);
    }

    // ── Editor Context Menu (Testing without entering Play Mode or in Play Mode)
    [ContextMenu("Toggle")]
    public void ContextToggle() => Toggle();

    [ContextMenu("Open")]
    public void ContextOpen() => Open();

    [ContextMenu("Close")]
    public void ContextClose() => Close();

    // ── Scene View Visual Gizmos ──────────────────────────────────────────────
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Transform t = pivotTransform != null ? pivotTransform : transform;
        Vector3 origin = t.position;
        Vector3 worldDir = t.TransformDirection(GetAxisVector(motionAxis));

        // Draw Pivot Marker
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(origin, 0.08f);

        if (movementType == MovementType.SlideLinear)
        {
            // Draw Slide Arrow & Destination
            Gizmos.color = Color.green;
            Vector3 dest = origin + worldDir * slideDistance;
            Gizmos.DrawLine(origin, dest);
            Gizmos.DrawWireCube(dest, Vector3.one * 0.1f);
        }
        else // Hinge
        {
            // Draw Rotation Axis & Arc Hint
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(origin, worldDir * 0.5f);
            Gizmos.DrawRay(origin, -worldDir * 0.5f);
        }
    }
#endif
}
