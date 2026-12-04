using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Player Cover Mechanic — allows the player to snap into cover near solid obstacles,
/// duck behind cover, and peek up when aiming (Right Mouse Button).
/// Works with both Burntwax FPS Engine and standalone FPSController setups.
/// </summary>
[DisallowMultipleComponent]
public class PlayerCover : MonoBehaviour
{
    [Header("Cover Detection")]
    [SerializeField] private float coverDetectDistance = 2.0f;
    [SerializeField] private float coverBreakDistance = 2.8f;
    [SerializeField] private float minCoverHeight = 0.7f;
    [SerializeField] private LayerMask coverMask = ~0;

    [Header("Duck & Peek")]
    [Tooltip("Vertical offset applied to the camera/eye pivot when ducked in cover.")]
    [SerializeField] private float duckCameraOffsetY = -0.42f;
    [SerializeField] private float transitionSpeed = 10f;
    [Tooltip("Damage multiplier while ducked behind cover (e.g. 0.5 = 50% damage reduction).")]
    [Range(0.1f, 1f)]
    [SerializeField] private float duckDamageMultiplier = 0.5f;

    [Header("UI Prompt")]
    [SerializeField] private bool showCoverPrompt = true;

    public bool IsNearCover { get; private set; }
    public bool IsInCover { get; private set; }
    public bool IsPeeking { get; private set; }
    public bool IsDuckedInCover => IsInCover && !IsPeeking;
    public float DuckDamageMultiplier => duckDamageMultiplier;

    private Collider _nearbyCoverCollider;
    private Collider _activeCoverCollider;
    private Vector3 _coverPoint;
    private Vector3 _coverNormal;

    private Camera _mainCam;
    private Transform _camOffsetTarget;
    private float _baseCamLocalY;
    private float _currentOffsetY;
    private bool _hasBaseCamY;

    private CapsuleCollider _bodyCollider;
    private float _baseColliderHeight;
    private Vector3 _baseColliderCenter;
    private bool _hasBaseCollider;

    private void Start()
    {
        ResolveReferences();
    }

    private void ResolveReferences()
    {
        if (_mainCam == null) _mainCam = Camera.main;

        if (_camOffsetTarget == null)
        {
            Transform camHolder = transform.Find("CameraHolder") ?? transform.Find("CamHolder");
            if (camHolder != null)
            {
                _camOffsetTarget = camHolder;
            }
            else if (_mainCam != null && _mainCam.transform.IsChildOf(transform))
            {
                _camOffsetTarget = _mainCam.transform;
            }
        }

        if (_camOffsetTarget != null && !_hasBaseCamY)
        {
            _baseCamLocalY = _camOffsetTarget.localPosition.y;
            _hasBaseCamY = true;
        }

        if (_bodyCollider == null)
        {
            _bodyCollider = GetComponentInChildren<CapsuleCollider>();
        }

        if (_bodyCollider != null && !_hasBaseCollider)
        {
            _baseColliderHeight = _bodyCollider.height;
            _baseColliderCenter = _bodyCollider.center;
            _hasBaseCollider = true;
        }
    }

    private void Update()
    {
        ResolveReferences();
        DetectNearbyCover();
        HandleCoverInput();
        UpdateCoverStance();
    }

    private void DetectNearbyCover()
    {
        Vector3 origin = transform.position + Vector3.up * 0.9f;
        Vector3 forward = _mainCam != null ? _mainCam.transform.forward : transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = transform.forward;
        forward.Normalize();

        IsNearCover = false;
        _nearbyCoverCollider = null;

        if (Physics.SphereCast(origin, 0.35f, forward, out RaycastHit hit, coverDetectDistance, coverMask, QueryTriggerInteraction.Ignore))
        {
            if (IsValidCoverCollider(hit.collider))
            {
                IsNearCover = true;
                _nearbyCoverCollider = hit.collider;
                _coverPoint = hit.point;
                _coverNormal = hit.normal;
            }
        }
        else
        {
            // Fallback: check immediate surroundings
            Collider[] nearby = Physics.OverlapSphere(origin, 1.35f, coverMask, QueryTriggerInteraction.Ignore);
            float bestDist = float.MaxValue;
            for (int i = 0; i < nearby.Length; i++)
            {
                Collider col = nearby[i];
                if (!IsValidCoverCollider(col)) continue;
                Vector3 closest = col.ClosestPoint(origin);
                float d = Vector3.Distance(origin, closest);
                if (d < bestDist)
                {
                    bestDist = d;
                    IsNearCover = true;
                    _nearbyCoverCollider = col;
                    _coverPoint = closest;
                    _coverNormal = (origin - closest).normalized;
                }
            }
        }

        // Auto-exit cover if player moves too far from the active cover object
        if (IsInCover)
        {
            if (_activeCoverCollider == null)
            {
                ExitCover();
            }
            else
            {
                Vector3 closest = _activeCoverCollider.ClosestPoint(transform.position);
                if (Vector3.Distance(transform.position, closest) > coverBreakDistance)
                {
                    ExitCover();
                }
            }
        }
    }

    private bool IsValidCoverCollider(Collider col)
    {
        if (col == null) return false;
        if (col.transform == transform || col.transform.IsChildOf(transform)) return false;
        if (col.GetComponentInParent<FPSEnemy>() != null) return false;
        if (col.bounds.size.y < minCoverHeight) return false;
        return true;
    }

    private void HandleCoverInput()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;

        if (kb != null && kb.vKey.wasPressedThisFrame)
        {
            if (IsInCover)
            {
                ExitCover();
            }
            else if (IsNearCover && _nearbyCoverCollider != null)
            {
                EnterCover(_nearbyCoverCollider);
            }
        }

        if (IsInCover)
        {
            IsPeeking = mouse != null && mouse.rightButton.isPressed;
        }
        else
        {
            IsPeeking = false;
        }
    }

    public void EnterCover(Collider coverCollider)
    {
        IsInCover = true;
        _activeCoverCollider = coverCollider;
        IsPeeking = false;
    }

    public void ExitCover()
    {
        IsInCover = false;
        IsPeeking = false;
        _activeCoverCollider = null;
    }

    private void UpdateCoverStance()
    {
        float targetOffsetY = (IsInCover && !IsPeeking) ? duckCameraOffsetY : 0f;
        _currentOffsetY = Mathf.Lerp(_currentOffsetY, targetOffsetY, transitionSpeed * Time.deltaTime);

        if (_camOffsetTarget != null && _hasBaseCamY)
        {
            Vector3 lp = _camOffsetTarget.localPosition;
            lp.y = _baseCamLocalY + _currentOffsetY;
            _camOffsetTarget.localPosition = lp;
        }

        if (_bodyCollider != null && _hasBaseCollider)
        {
            float scale = (IsInCover && !IsPeeking) ? 0.65f : 1f;
            float targetH = _baseColliderHeight * scale;
            _bodyCollider.height = Mathf.Lerp(_bodyCollider.height, targetH, transitionSpeed * Time.deltaTime);

            Vector3 targetCenter = _baseColliderCenter;
            targetCenter.y = _baseColliderCenter.y - (_baseColliderHeight - _bodyCollider.height) * 0.5f;
            _bodyCollider.center = targetCenter;
        }
    }

    private void OnGUI()
    {
        if (!showCoverPrompt) return;

        if (IsInCover)
        {
            string msg = IsPeeking
                ? "PEEKING — Release [RMB] to Duck | [V] Exit Cover"
                : "IN COVER — Hold [RMB] to Peek | [V] Exit Cover";
            DrawBottomPrompt(msg, new Color(0.2f, 0.85f, 1f, 0.92f));
        }
        else if (IsNearCover)
        {
            DrawBottomPrompt("[V] Take Cover", new Color(1f, 1f, 1f, 0.9f));
        }
    }

    private static void DrawBottomPrompt(string text, Color color)
    {
        GUIStyle style = new GUIStyle(GUI.skin.label)
        {
            alignment = TextAnchor.MiddleCenter,
            fontSize = 15,
            fontStyle = FontStyle.Bold
        };
        style.normal.textColor = color;

        float w = 420f;
        float h = 30f;
        Rect r = new Rect((Screen.width - w) * 0.5f, Screen.height - 95f, w, h);
        GUI.Label(r, text, style);
    }
}
