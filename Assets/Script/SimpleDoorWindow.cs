using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Minimal Door/Window controller for Swing and Slide motion.
/// Triggers interaction events on input without audio or physics dependencies.
/// </summary>
public class SimpleDoorWindow : MonoBehaviour, IInteractable
{
    public enum MotionType
    {
        Swing,
        Slide
    }

    public enum MotionAxis
    {
        X,
        Y,
        Z
    }

    [Header("Settings")]
    [SerializeField] private string objectName = "Door";
    [SerializeField] private MotionType motionType = MotionType.Swing;
    [SerializeField] private MotionAxis axis = MotionAxis.Y;
    [SerializeField] private float openAngle = 90f;
    [SerializeField] private float slideDistance = 1.5f;
    [SerializeField] private float duration = 0.5f;
    [Tooltip("Optional pivot or target transform. If unassigned, uses this object's transform.")]
    [SerializeField] private Transform targetTransform;

    [Header("Events")]
    [Tooltip("Fired whenever the object is interacted with.")]
    public UnityEvent onInteract;
    [Tooltip("Fired when opening begins.")]
    public UnityEvent onOpen;
    [Tooltip("Fired when closing begins.")]
    public UnityEvent onClose;

    private Vector3 _startPos;
    private Quaternion _startRot;
    private Coroutine _coroutine;
    private float _progress = 0f;
    private bool _isOpen = false;

    public bool IsOpen => _isOpen;
    public string InteractLabel => _isOpen ? $"Close {objectName}" : $"Open {objectName}";

    private void Awake()
    {
        if (targetTransform == null)
            targetTransform = transform;

        _startPos = targetTransform.localPosition;
        _startRot = targetTransform.localRotation;
    }

    // ── IInteractable Implementation (FPSInteractor support) ───────────────────
    public bool CanInteract(FPSInteractor interactor) => true;

    public void Interact(FPSInteractor interactor) => Toggle();

    // ── Standalone Interaction Methods (Raycast / PlayerPickup support) ───────
    public void Interact() => Toggle();
    public void Interact(Transform player) => Toggle();

    public void Toggle()
    {
        SetState(!_isOpen);
    }

    public void Open() => SetState(true);
    public void Close() => SetState(false);

    public void SetState(bool open)
    {
        _isOpen = open;
        onInteract?.Invoke();

        if (open)
            onOpen?.Invoke();
        else
            onClose?.Invoke();

        if (_coroutine != null)
            StopCoroutine(_coroutine);

        _coroutine = StartCoroutine(Animate(open ? 1f : 0f));
    }

    private IEnumerator Animate(float target)
    {
        float start = _progress;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            _progress = Mathf.Lerp(start, target, elapsed / Mathf.Max(0.001f, duration));
            ApplyMovement(_progress);
            yield return null;
        }

        _progress = target;
        ApplyMovement(_progress);
        _coroutine = null;
    }

    private void ApplyMovement(float t)
    {
        Vector3 dir = GetAxisVector(axis);

        if (motionType == MotionType.Swing)
        {
            targetTransform.localRotation = _startRot * Quaternion.AngleAxis(openAngle * t, dir);
        }
        else // Slide
        {
            targetTransform.localPosition = _startPos + dir * (slideDistance * t);
        }
    }

    private Vector3 GetAxisVector(MotionAxis a)
    {
        switch (a)
        {
            case MotionAxis.X: return Vector3.right;
            case MotionAxis.Y: return Vector3.up;
            case MotionAxis.Z: return Vector3.forward;
            default: return Vector3.up;
        }
    }
}
