using UnityEngine;
using TMPro;

/// <summary>
/// World Label — a billboard TextMeshPro label that always faces the player camera.
/// Attach as a child of any interactable object.
///
/// Setup:
///   1. Create a child GameObject on your pickup.
///   2. Attach this component.
///   3. Add a TextMeshPro component on the same GameObject.
///   4. (Optional) Set visibleRange to control when the label appears.
/// </summary>
[RequireComponent(typeof(TextMeshPro))]
public class WorldLabel : MonoBehaviour
{
    // ── Inspector ─────────────────────────────────────────────────────────────
    [Header("World Label")]
    [SerializeField] private float  visibleRange = 8f;
    [SerializeField] private float  floatSpeed   = 0.8f;
    [SerializeField] private float  floatAmount  = 0.12f;

    // ── Private ───────────────────────────────────────────────────────────────
    private TextMeshPro _tmp;
    private Transform   _cam;
    private Vector3     _baseLocalPos;

    // ── Unity Lifecycle ───────────────────────────────────────────────────────
    private void Awake()
    {
        _tmp          = GetComponent<TextMeshPro>();
        _baseLocalPos = transform.localPosition;
    }

    private void Start()
    {
        // Find main camera — works with FPSController camera
        Camera mainCam = Camera.main;
        if (mainCam != null)
            _cam = mainCam.transform;
    }

    private void Update()
    {
        if (_cam == null)
        {
            if (Camera.main != null) _cam = Camera.main.transform;
            else return;
        }

        // Distance-based visibility
        float dist = Vector3.Distance(transform.position, _cam.position);
        bool  show = dist <= visibleRange;
        _tmp.enabled = show;

        if (!show) return;

        // Billboard — face camera view
        transform.rotation = _cam.rotation;

        // Gentle float bob
        float bob = Mathf.Sin(Time.time * floatSpeed * Mathf.PI) * floatAmount;
        transform.localPosition = _baseLocalPos + new Vector3(0f, bob, 0f);

        // Fade near edges of range (optional alpha fade)
        float alpha = Mathf.InverseLerp(visibleRange, visibleRange * 0.5f, dist);
        Color c = _tmp.color;
        c.a = alpha;
        _tmp.color = c;
    }

    // ── Public API ────────────────────────────────────────────────────────────
    /// <summary>Change the displayed text from code.</summary>
    public void SetLabel(string text) => _tmp.text = text;
}
