using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Core FPS Player Controller — New Input System version.
/// Handles: WASD movement, sprinting, crouching, jumping, and mouse-look camera.
///
/// Setup:
///   1. Add this component to a GameObject with a CharacterController.
///   2. Assign a child Camera GameObject to the 'playerCamera' field.
///   3. Create an empty child GameObject under the Camera named "WeaponHolder" and assign it.
///   4. Drag your InputSystem_Actions.inputactions asset into the 'inputActions' field.
///   5. Optionally assign a groundCheck Transform for precise ground detection.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class FPSController : MonoBehaviour
{
    // ── Header ──────────────────────────────────────────────────────────────
    [Header("Movement")]
    [SerializeField] private float walkSpeed    = 5f;
    [SerializeField] private float sprintSpeed  = 9f;
    [SerializeField] private float crouchSpeed  = 2.5f;
    [SerializeField] private float jumpHeight   = 1.5f;
    [SerializeField] private float gravity      = -19.62f;

    [Header("Ground Detection")]
    [SerializeField] private Transform groundCheck;
    [SerializeField] private float     groundDistance = 0.3f;
    [SerializeField] private LayerMask groundMask;

    [Header("Camera Look")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float   mouseSensitivity = 0.1f;   // pixel-delta scale; keep small
    [SerializeField] private float   maxLookAngle     = 80f;

    [Header("Weapon Holder")]
    [Tooltip("Empty child Transform (under Camera) where weapons are parented. Falls back to the camera transform if left empty.")]
    [SerializeField] private Transform weaponHolder;

    [Header("Crouch")]
    [Tooltip("If true, pressing crouch toggles. If false, crouch is held (standard FPS).")]
    [SerializeField] private bool  toggleCrouch           = false;
    [SerializeField] private float standingHeight         = 2f;
    [SerializeField] private float crouchingHeight        = 1f;
    [Tooltip("Distance the camera drops below standing height when crouched.")]
    [SerializeField] private float crouchCameraOffset     = 0.65f;
    [SerializeField] private float crouchTransitionSpeed  = 10f;

    [Header("Head Bob")]
    [SerializeField] private bool  enableHeadBob          = true;
    [SerializeField] private float bobFrequency           = 10f;
    [SerializeField] private float bobAmplitude           = 0.05f;
    [SerializeField] private float sprintBobMultiplier    = 1.6f;

#pragma warning disable CS0414
    [Header("Debug Gizmos")]
    [Tooltip("Master toggle to enable/disable raycast and ground check gizmos.")]
    [SerializeField] private bool  showGizmos             = true;
    [Tooltip("If true, draws gizmos even when the Player is not selected in the Hierarchy.")]
    [SerializeField] private bool  drawGizmosAlways       = false;
    [Tooltip("Visualize camera forward view/aim raycast and surface hit point.")]
    [SerializeField] private bool  showAimRaycastGizmo    = true;
    [SerializeField] private float aimRaycastDistance     = 50f;
    [SerializeField] private Color aimHitColor            = Color.red;
    [SerializeField] private Color aimMissColor           = new Color(1f, 0.5f, 0.2f, 0.4f);
    [Tooltip("Visualize ground check sphere and raycast.")]
    [SerializeField] private bool  showGroundCheckGizmo   = true;
    [Tooltip("Visualize crouch stand-up ceiling clearance spherecast.")]
    [SerializeField] private bool  showCrouchClearanceGizmo = true;
#pragma warning restore CS0414

    // ── Private State ────────────────────────────────────────────────────────
    private CharacterController _cc;
    private Vector3 _velocity;
    private float   _xRotation;
    private bool    _isGrounded;
    private bool    _isCrouching;
    private bool    _isSprinting;
    private float   _targetHeight;
    private Vector3 _cameraDefaultLocalPos;
    private float   _currentCrouchOffset;
    private Vector3 _headBobOffset;
    private float   _bobTimer;
    private Vector3 _cameraRecoilOffset;

    // ── Input State (set by callbacks, consumed in Update) ───────────────────
    private Vector2 _moveInput;
    private Vector2 _lookInput;
    private bool    _jumpConsumed;
    private bool    _sprintHeld;
    private bool    _crouchHeldInput;
    private bool    _crouchToggleInput;

    // ── Input Actions ────────────────────────────────────────────────────────
    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;

    private InputAction _moveAction;
    private InputAction _lookAction;
    private InputAction _jumpAction;
    private InputAction _sprintAction;
    private InputAction _crouchAction;

    // ── Public Properties (read by other systems) ────────────────────────────
    public bool      IsGrounded   => _isGrounded;
    public bool      IsCrouching  => _isCrouching;
    public bool      IsSprinting  => _isSprinting;
    public float     CurrentSpeed => _isSprinting ? sprintSpeed : (_isCrouching ? crouchSpeed : walkSpeed);
    public Camera    PlayerCamera => playerCamera;

    /// <summary>The attach point where weapons should be parented and positioned.</summary>
    public Transform WeaponHolder => weaponHolder != null ? weaponHolder : playerCamera.transform;

    // ── Unity Lifecycle ──────────────────────────────────────────────────────
    private void Awake()
    {
        _cc = GetComponent<CharacterController>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible   = false;

        if (groundMask.value == 0)
        {
            groundMask = LayerMask.GetMask("Default", "terrain");
            if (groundMask.value == 0) groundMask = ~LayerMask.GetMask("Ignore Raycast");
        }

        if (_cc != null && standingHeight <= crouchingHeight)
        {
            standingHeight = Mathf.Max(2f, _cc.height);
        }

        _targetHeight = standingHeight;

        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();

        if (playerCamera != null)
        {
            _cameraDefaultLocalPos = playerCamera.transform.localPosition;
            _currentCrouchOffset   = 0f;
        }

        // Resolve actions from the asset
        var map    = inputActions.FindActionMap("Player", throwIfNotFound: true);
        _moveAction   = map.FindAction("Move",   throwIfNotFound: true);
        _lookAction   = map.FindAction("Look",   throwIfNotFound: true);
        _jumpAction   = map.FindAction("Jump",   throwIfNotFound: true);
        _sprintAction = map.FindAction("Sprint", throwIfNotFound: true);
        _crouchAction = map.FindAction("Crouch", throwIfNotFound: true);
    }

    private void OnEnable()
    {
        _moveAction.Enable();
        _lookAction.Enable();
        _jumpAction.Enable();
        _sprintAction.Enable();
        _crouchAction.Enable();

        _moveAction.performed   += OnMove;
        _moveAction.canceled    += OnMove;
        _lookAction.performed   += OnLook;
        _lookAction.canceled    += OnLook;
        _jumpAction.performed   += OnJump;
        _sprintAction.performed += OnSprintStarted;
        _sprintAction.canceled  += OnSprintCanceled;
        _crouchAction.performed += OnCrouchPerformed;
        _crouchAction.canceled  += OnCrouchCanceled;
    }

    private void OnDisable()
    {
        _moveAction.performed   -= OnMove;
        _moveAction.canceled    -= OnMove;
        _lookAction.performed   -= OnLook;
        _lookAction.canceled    -= OnLook;
        _jumpAction.performed   -= OnJump;
        _sprintAction.performed -= OnSprintStarted;
        _sprintAction.canceled  -= OnSprintCanceled;
        _crouchAction.performed -= OnCrouchPerformed;
        _crouchAction.canceled  -= OnCrouchCanceled;

        _moveAction.Disable();
        _lookAction.Disable();
        _jumpAction.Disable();
        _sprintAction.Disable();
        _crouchAction.Disable();
    }

    private void Update()
    {
        HandleGroundCheck();
        HandleMouseLook();
        HandleMovement();
        HandleHeadBob();
        HandleCrouch();
    }

    // ── Input Callbacks ──────────────────────────────────────────────────────
    private void OnMove(InputAction.CallbackContext ctx)           => _moveInput   = ctx.ReadValue<Vector2>();
    private void OnLook(InputAction.CallbackContext ctx)           => _lookInput   = ctx.ReadValue<Vector2>();
    private void OnJump(InputAction.CallbackContext ctx)           => _jumpConsumed = true;
    private void OnSprintStarted(InputAction.CallbackContext ctx)  => _sprintHeld  = true;
    private void OnSprintCanceled(InputAction.CallbackContext ctx) => _sprintHeld  = false;
    private void OnCrouchPerformed(InputAction.CallbackContext ctx)
    {
        _crouchHeldInput   = true;
        _crouchToggleInput = true;
    }
    private void OnCrouchCanceled(InputAction.CallbackContext ctx)
    {
        _crouchHeldInput = false;
    }

    // ── Ground Check ─────────────────────────────────────────────────────────
    private void HandleGroundCheck()
    {
        Vector3 origin = groundCheck != null
            ? groundCheck.position
            : transform.position + _cc.center + Vector3.down * (_cc.height * 0.5f - 0.1f);

        _isGrounded = _cc.isGrounded || Physics.CheckSphere(origin, groundDistance, groundMask);

        if (_isGrounded && _velocity.y < 0f)
            _velocity.y = -2f;
    }

    // ── Mouse Look ───────────────────────────────────────────────────────────
    private void HandleMouseLook()
    {
        if (Cursor.lockState != CursorLockMode.Locked) return;

        // _lookInput for mouse is pixel-delta (already per-frame); no Time.deltaTime needed.
        float lookX = _lookInput.x * mouseSensitivity;
        float lookY = _lookInput.y * mouseSensitivity;

        _xRotation -= lookY;
        _xRotation  = Mathf.Clamp(_xRotation, -maxLookAngle, maxLookAngle);

        float finalPitch = Mathf.Clamp(_xRotation + _cameraRecoilOffset.x, -maxLookAngle, maxLookAngle);
        playerCamera.transform.localRotation = Quaternion.Euler(finalPitch, _cameraRecoilOffset.y, _cameraRecoilOffset.z);
        transform.Rotate(Vector3.up * lookX);
    }

    /// <summary>Applies procedural additive camera recoil offset without overriding mouse look.</summary>
    public void SetCameraRecoilOffset(Vector3 offset)
    {
        _cameraRecoilOffset = offset;
    }

    /// <summary>Permanently adds pitch and yaw to player view angle (requiring mouse pull-down).</summary>
    public void AddViewKick(float pitchKick, float yawKick = 0f)
    {
        _xRotation -= pitchKick;
        _xRotation = Mathf.Clamp(_xRotation, -maxLookAngle, maxLookAngle);
        if (Mathf.Abs(yawKick) > 0.001f)
        {
            transform.Rotate(Vector3.up * yawKick);
        }
    }

    // ── Movement ─────────────────────────────────────────────────────────────
    private void HandleMovement()
    {
        float x = _moveInput.x;
        float z = _moveInput.y;

        _isSprinting = _sprintHeld && !_isCrouching && z > 0f;

        float speed = _isSprinting ? sprintSpeed : (_isCrouching ? crouchSpeed : walkSpeed);
        Vector3 move = (transform.right * x + transform.forward * z).normalized * speed;

        // Jump — consume flag so it only fires once per press
        if (_jumpConsumed && _isGrounded && !_isCrouching)
            _velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        _jumpConsumed = false;

        // Gravity
        _velocity.y += gravity * Time.deltaTime;

        _cc.Move((move + Vector3.up * _velocity.y) * Time.deltaTime);
    }

    // ── Crouch ───────────────────────────────────────────────────────────────
    private void HandleCrouch()
    {
        if (toggleCrouch)
        {
            if (_crouchToggleInput)
            {
                _crouchToggleInput = false;
                if (_isCrouching)
                {
                    if (CanStandUp())
                        _isCrouching = false;
                }
                else
                {
                    _isCrouching = true;
                }
            }
        }
        else
        {
            if (_crouchHeldInput)
            {
                _isCrouching = true;
            }
            else if (_isCrouching)
            {
                if (CanStandUp())
                    _isCrouching = false;
            }
        }

        _targetHeight = _isCrouching ? crouchingHeight : standingHeight;

        // Smoothly adjust CharacterController height and center
        if (!Mathf.Approximately(_cc.height, _targetHeight))
        {
            _cc.height = Mathf.Lerp(_cc.height, _targetHeight, crouchTransitionSpeed * Time.deltaTime);
            _cc.center = new Vector3(0f, _cc.height * 0.5f, 0f);

            if (Mathf.Abs(_cc.height - _targetHeight) < 0.001f)
            {
                _cc.height = _targetHeight;
                _cc.center = new Vector3(0f, _targetHeight * 0.5f, 0f);
            }
        }

        // Smoothly adjust camera crouch offset (lowers camera from default position, returns to 0 on uncrouch)
        if (playerCamera != null)
        {
            float targetOffset = _isCrouching ? crouchCameraOffset : 0f;
            _currentCrouchOffset = Mathf.MoveTowards(_currentCrouchOffset, targetOffset, crouchTransitionSpeed * Time.deltaTime);

            Vector3 baseCamPos = _cameraDefaultLocalPos - new Vector3(0f, _currentCrouchOffset, 0f);
            playerCamera.transform.localPosition = baseCamPos + _headBobOffset;
        }
    }

    private bool CanStandUp()
    {
        if (_cc == null) return true;

        float clearanceDistance = standingHeight - crouchingHeight;
        if (clearanceDistance <= 0.05f) return true;

        // Origin at head level while crouched
        Vector3 origin = transform.position + Vector3.up * crouchingHeight;
        float radius = Mathf.Max(0.1f, _cc.radius * 0.8f);

        LayerMask mask = groundMask.value != 0 ? groundMask : ~LayerMask.GetMask("Ignore Raycast");
        bool blocked = Physics.SphereCast(origin, radius, Vector3.up, out _, clearanceDistance, mask, QueryTriggerInteraction.Ignore);
        return !blocked;
    }

    // ── Head Bob ─────────────────────────────────────────────────────────────
    private void HandleHeadBob()
    {
        if (!enableHeadBob || playerCamera == null)
        {
            _headBobOffset = Vector3.MoveTowards(_headBobOffset, Vector3.zero, Time.deltaTime * 5f);
            return;
        }

        bool isMoving = _cc.velocity.sqrMagnitude > 0.1f && _isGrounded;
        if (isMoving)
        {
            float speedMultiplier = _isSprinting ? sprintBobMultiplier : (_isCrouching ? 0.7f : 1f);
            _bobTimer += Time.deltaTime * bobFrequency * speedMultiplier;

            Vector3 targetBob = new Vector3(
                Mathf.Sin(_bobTimer)            * bobAmplitude,
                Mathf.Abs(Mathf.Sin(_bobTimer)) * bobAmplitude,
                0f
            );
            _headBobOffset = Vector3.Lerp(_headBobOffset, targetBob, Time.deltaTime * 10f);
        }
        else
        {
            _bobTimer = 0f;
            _headBobOffset = Vector3.MoveTowards(_headBobOffset, Vector3.zero, Time.deltaTime * 5f);
        }
    }

    // ── Gizmos / Debug Visualization ─────────────────────────────────────────
#if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (showGizmos && drawGizmosAlways)
        {
            DrawAllGizmos();
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (showGizmos && !drawGizmosAlways)
        {
            DrawAllGizmos();
        }
    }

    private void DrawAllGizmos()
    {
        if (showAimRaycastGizmo) DrawAimRaycastGizmo();
        if (showGroundCheckGizmo) DrawGroundCheckGizmo();
        if (showCrouchClearanceGizmo) DrawCrouchClearanceGizmo();
    }

    private void DrawAimRaycastGizmo()
    {
        Camera cam = playerCamera != null ? playerCamera : GetComponentInChildren<Camera>();
        Vector3 rayOrigin = cam != null ? cam.transform.position : transform.position + Vector3.up * 1.6f;
        Vector3 rayDir = cam != null ? cam.transform.forward : transform.forward;

        LayerMask mask = ~LayerMask.GetMask("Ignore Raycast");
        bool hasHit = Physics.Raycast(rayOrigin, rayDir, out RaycastHit hit, aimRaycastDistance, mask, QueryTriggerInteraction.Ignore);

        if (hasHit)
        {
            // Ray line to hit point
            Gizmos.color = aimHitColor;
            Gizmos.DrawLine(rayOrigin, hit.point);

            // Hit point sphere
            Gizmos.DrawSphere(hit.point, 0.08f);

            // Surface normal indicator
            Gizmos.color = Color.magenta;
            Gizmos.DrawRay(hit.point, hit.normal * 0.4f);

            // Scene view label with hit details
            GUIStyle labelStyle = new GUIStyle();
            labelStyle.normal.textColor = Color.yellow;
            labelStyle.fontSize = 11;
            labelStyle.fontStyle = FontStyle.Bold;

            string tagInfo = hit.collider.GetComponentInParent<IInteractable>() != null ? " [Interactable]" :
                            (hit.collider.GetComponentInParent<IDamageable>() != null ? " [Damageable]" : "");
            Handles.Label(hit.point + hit.normal * 0.15f, $"{hit.collider.name}{tagInfo} ({hit.distance:F1}m)", labelStyle);
        }
        else
        {
            // Miss ray to max distance
            Gizmos.color = aimMissColor;
            Gizmos.DrawRay(rayOrigin, rayDir * aimRaycastDistance);
        }
    }

    private void DrawGroundCheckGizmo()
    {
        CharacterController cc = _cc != null ? _cc : GetComponent<CharacterController>();
        Vector3 origin;
        if (groundCheck != null)
        {
            origin = groundCheck.position;
        }
        else if (cc != null)
        {
            origin = transform.position + cc.center + Vector3.down * (cc.height * 0.5f - 0.1f);
        }
        else
        {
            origin = transform.position + Vector3.down * 0.1f;
        }

        bool grounded = Application.isPlaying ? _isGrounded : Physics.CheckSphere(origin, groundDistance, groundMask);
        Gizmos.color = grounded ? new Color(0f, 1f, 0.2f, 0.8f) : new Color(1f, 0.25f, 0.25f, 0.8f);

        // Ground detection sphere
        Gizmos.DrawWireSphere(origin, groundDistance);

        // Ground surface ray probe
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundDistance * 2.5f, groundMask))
        {
            Gizmos.color = Color.green;
            Gizmos.DrawLine(origin, hit.point);
            Gizmos.DrawWireSphere(hit.point, 0.04f);
        }
    }

    private void DrawCrouchClearanceGizmo()
    {
        CharacterController cc = _cc != null ? _cc : GetComponent<CharacterController>();
        float radius = cc != null ? Mathf.Max(0.1f, cc.radius * 0.8f) : 0.4f;
        float clearanceDistance = standingHeight - crouchingHeight;
        if (clearanceDistance <= 0.05f) return;

        Vector3 origin = transform.position + Vector3.up * crouchingHeight;
        Vector3 top = origin + Vector3.up * clearanceDistance;

        LayerMask mask = groundMask.value != 0 ? groundMask : ~LayerMask.GetMask("Ignore Raycast");
        bool blocked = Physics.SphereCast(origin, radius, Vector3.up, out RaycastHit hit, clearanceDistance, mask, QueryTriggerInteraction.Ignore);

        Gizmos.color = blocked ? new Color(1f, 0.2f, 0.2f, 0.6f) : new Color(0f, 0.8f, 1f, 0.6f);
        Gizmos.DrawWireSphere(origin, radius);
        Gizmos.DrawWireSphere(top, radius);
        Gizmos.DrawLine(origin + Vector3.left * radius, top + Vector3.left * radius);
        Gizmos.DrawLine(origin + Vector3.right * radius, top + Vector3.right * radius);
        Gizmos.DrawLine(origin + Vector3.forward * radius, top + Vector3.forward * radius);
        Gizmos.DrawLine(origin + Vector3.back * radius, top + Vector3.back * radius);

        if (blocked)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(hit.point, 0.08f);
            Handles.Label(hit.point, $"Ceiling Blocked: {hit.collider.name}");
        }
    }
#endif
}
