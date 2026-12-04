using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// FPS Weapon — handles shooting, reloading, ammo tracking, and muzzle flash.
///
/// Setup:
///   1. Attach to the weapon GameObject (child of Camera).
///   2. Assign the muzzle point (tip of barrel) to 'muzzlePoint'.
///   3. Assign a ParticleSystem to 'muzzleFlashFX'.
///   4. Assign an AudioSource with fire/reload/empty clips.
///   5. Optionally assign an Animator with "Fire", "Reload", "Idle" triggers.
/// </summary>
public class FPSWeapon : MonoBehaviour
{
    // ── Weapon Config ────────────────────────────────────────────────────────
    [Header("Weapon Stats")]
    [SerializeField] private string weaponName       = "Rifle";
    [SerializeField] private float  damage           = 25f;
    [SerializeField] private float  range            = 100f;
    [SerializeField] private float  fireRate         = 0.1f;    // seconds between shots
    [SerializeField] private bool   isAutomatic      = true;
    [SerializeField] private float  reloadTime       = 2.0f;
    [SerializeField] private int    magazineSize     = 30;
    [SerializeField] private int    maxReserveAmmo   = 150;
    [Tooltip("Shared with enemy gun profiles to keep the same weapon stats and sounds.")]
    [SerializeField] private EnemyGunProfile sharedWeaponSettings;

    [Header("Spread / Recoil")]
    [SerializeField] private float baseSpread        = 0.01f;   // base inaccuracy
    [SerializeField] private float sprintSpreadMulti = 3.0f;    // worse accuracy while moving
    [SerializeField] private float recoilX           = -2f;     // camera pitch kick per shot
    [SerializeField] private float recoilY           = 0.5f;    // camera yaw kick per shot
    [SerializeField] private float recoilReturnSpeed = 8f;

    [Header("Camera Recoil (View Kick)")]
    [Tooltip("How snappy/fast the camera springs toward the kick angle.")]
    [SerializeField] private float cameraRecoilSnappiness = 18f;
    [Tooltip("Fraction of recoil that permanently shifts view angle (requiring mouse pull-down). 0 = full recovery.")]
    [Range(0f, 1f)]
    [SerializeField] private float permanentKickRatio     = 0.15f;

    [Header("Weapon Kickback (Procedural Gun Kick)")]
    [Tooltip("Enable physical recoil kick on the weapon model.")]
    [SerializeField] private bool  enableWeaponKick       = true;
    [Tooltip("Backward translation kick towards player (meters).")]
    [SerializeField] private float kickBackZ              = 0.045f;
    [Tooltip("Upward translation kick (meters).")]
    [SerializeField] private float kickUpY                = 0.012f;
    [Tooltip("Sideways translation kick randomness (meters).")]
    [SerializeField] private float kickSideX              = 0.004f;
    [Tooltip("Barrel upward pitch kick (degrees).")]
    [SerializeField] private float kickRotX               = 3.2f;
    [Tooltip("Barrel horizontal yaw randomness (degrees).")]
    [SerializeField] private float kickRotY               = 0.8f;
    [Tooltip("Barrel tilt/roll randomness (degrees).")]
    [SerializeField] private float kickRotZ               = 1.2f;
    [Tooltip("How quickly the gun kicks backward on shot.")]
    [SerializeField] private float weaponRecoilSnappiness = 24f;
    [Tooltip("How quickly the gun springs back to rest.")]
    [SerializeField] private float weaponRecoilReturn     = 12f;

    [Header("Dynamic Spread Bloom")]
    [Tooltip("Spread added per consecutive shot in automatic fire.")]
    [SerializeField] private float spreadPerShot          = 0.004f;
    [Tooltip("Maximum spread cap under sustained automatic spray.")]
    [SerializeField] private float maxSpread              = 0.06f;
    [Tooltip("Speed at which spread recovers back to baseSpread after firing stops.")]
    [SerializeField] private float spreadRecoverySpeed    = 10f;

    [Header("References")]
    [SerializeField] private Camera          playerCamera;
    [SerializeField] private Transform       muzzlePoint;
    [SerializeField] private ParticleSystem  muzzleFlashFX;
    [SerializeField] private GameObject      bulletHolePrefab;
    [SerializeField] private Animator        weaponAnimator;

    [Header("Audio")]
    [SerializeField] private AudioSource     audioSource;
    [SerializeField] private AudioClip       fireClip;
    [SerializeField] private AudioClip       reloadClip;
    [SerializeField] private AudioClip       emptyClip;
    [SerializeField] private AudioClip       drawClip;
    [SerializeField] private AudioClip[]     fireClips;
    [SerializeField] private AudioClip[]     shotTailClips;
    [SerializeField, Range(0f, 1f)] private float shotTailVolume = 0.55f;
    [SerializeField, Min(0f)] private float shotTailDelay = 0.12f;
    [SerializeField] private AudioClip[] reloadSequenceClips;

    [Header("Bullet Hole")]
    [SerializeField] private float bulletHoleLifetime = 10f;

    // ── Private State ────────────────────────────────────────────────────────
    private int   _currentAmmo;
    private int   _reserveAmmo;
    private float _nextFireTime;
    private bool  _isReloading;
    private bool  _isDrawing;

    private FPSController _fpsController;

    // Recoil State
    private Vector3    _targetCameraRecoil;
    private Vector3    _currentCameraRecoil;
    private Vector3    _defaultLocalPos;
    private Quaternion _defaultLocalRot;
    private Vector3    _targetWeaponPosRecoil;
    private Vector3    _currentWeaponPosRecoil;
    private Vector3    _targetWeaponRotRecoil;
    private Vector3    _currentWeaponRotRecoil;
    private float      _currentSpreadBloom;

    // ── Input State ──────────────────────────────────────────────────────────
    private bool _fireHeld;       // true while Attack is held (auto)
    private bool _firePressed;    // true for one frame on press (semi)

    // ── Input Actions ────────────────────────────────────────────────────────
    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;

    private InputAction _attackAction;

    // ── Public Properties ────────────────────────────────────────────────────
    public int    CurrentAmmo   => _currentAmmo;
    public int    ReserveAmmo   => _reserveAmmo;
    public int    MagazineSize  => magazineSize;
    public bool   IsReloading   => _isReloading;
    public string WeaponName    => weaponName;
    public float  BaseSpread    => baseSpread;
    public float  CurrentSpread => baseSpread + _currentSpreadBloom;
    public Transform MuzzlePoint => muzzlePoint;
    public ParticleSystem MuzzleFlashFX => muzzleFlashFX;
    public AudioClip FireClip => fireClip;
    public AudioClip ReloadClip => reloadClip;

    // Events for UI
    public System.Action OnAmmoChanged;

    // ── Unity Lifecycle ──────────────────────────────────────────────────────
    private void Awake()
    {
        ApplySharedWeaponSettings();
        _currentAmmo   = magazineSize;
        _reserveAmmo   = maxReserveAmmo;
        _fpsController = GetComponentInParent<FPSController>();

        if (_fpsController == null)
        {
            // Not a player weapon (e.g. held by AI or in pickup/preview)
            enabled = false;
            return;
        }

        if (playerCamera == null && _fpsController != null)
            playerCamera = _fpsController.PlayerCamera;

        _defaultLocalPos = transform.localPosition;
        _defaultLocalRot = transform.localRotation;

        // Resolve action from asset
        var map    = inputActions.FindActionMap("Player", throwIfNotFound: true);
        _attackAction = map.FindAction("Attack", throwIfNotFound: true);
    }

    private void ApplySharedWeaponSettings()
    {
        if (sharedWeaponSettings == null) return;
        weaponName = sharedWeaponSettings.gunName;
        damage = sharedWeaponSettings.damage;
        range = sharedWeaponSettings.rangedRange;
        fireRate = sharedWeaponSettings.fireInterval;
        isAutomatic = sharedWeaponSettings.isAutomatic;
        reloadTime = sharedWeaponSettings.reloadTime;
        magazineSize = sharedWeaponSettings.magazineSize;
        maxReserveAmmo = sharedWeaponSettings.maxReserveAmmo;
        baseSpread = sharedWeaponSettings.baseSpread;
        fireClips = sharedWeaponSettings.gunshotVariants;
        shotTailClips = sharedWeaponSettings.tailClips;
        shotTailVolume = sharedWeaponSettings.tailVolume;
        shotTailDelay = sharedWeaponSettings.tailDelay;
        reloadSequenceClips = sharedWeaponSettings.reloadSequenceClips;
    }

    private void OnEnable()
    {
        _isReloading = false;
        _isDrawing   = true;

        // Reset recoil state on weapon draw
        _targetCameraRecoil     = Vector3.zero;
        _currentCameraRecoil    = Vector3.zero;
        _targetWeaponPosRecoil  = Vector3.zero;
        _currentWeaponPosRecoil = Vector3.zero;
        _targetWeaponRotRecoil  = Vector3.zero;
        _currentWeaponRotRecoil = Vector3.zero;
        _currentSpreadBloom     = 0f;

        PlayAnimation("Draw");
        PlaySound(drawClip);
        Invoke(nameof(FinishDraw), 0.5f);

        if (_attackAction != null)
        {
            _attackAction.Enable();
            _attackAction.performed += OnAttackPerformed;
            _attackAction.canceled  += OnAttackCanceled;
        }
    }

    private void OnDisable()
    {
        if (_attackAction != null)
        {
            _attackAction.performed -= OnAttackPerformed;
            _attackAction.canceled  -= OnAttackCanceled;
            _attackAction.Disable();
        }

        if (_fpsController != null)
        {
            _fpsController.SetCameraRecoilOffset(Vector3.zero);
        }

        transform.localPosition = _defaultLocalPos;
        transform.localRotation = _defaultLocalRot;
    }

    private void Update()
    {
        if (_isReloading || _isDrawing)
        {
            HandleRecoilReturn();
            return;
        }

        HandleFiring();
        HandleReloadKey();
        HandleRecoilReturn();

        // Consume single-shot flag every frame
        _firePressed  = false;
    }

    private void LateUpdate()
    {
        if (enableWeaponKick)
        {
            transform.localPosition = _defaultLocalPos + _currentWeaponPosRecoil;
            transform.localRotation = _defaultLocalRot * Quaternion.Euler(_currentWeaponRotRecoil);
        }
    }

    // ── Input Callbacks ──────────────────────────────────────────────────────
    private void OnAttackPerformed(InputAction.CallbackContext ctx)
    {
        _fireHeld    = true;
        _firePressed = true;   // latch for semi-auto
    }

    private void OnAttackCanceled(InputAction.CallbackContext ctx)
    {
        _fireHeld = false;
    }

    // ── Draw ─────────────────────────────────────────────────────────────────
    private void FinishDraw() => _isDrawing = false;

    // ── Firing ───────────────────────────────────────────────────────────────
    private void HandleFiring()
    {
        if (Cursor.lockState != CursorLockMode.Locked) return;

        bool fireInput = isAutomatic ? _fireHeld : _firePressed;

        if (!fireInput) return;
        if (Time.time < _nextFireTime) return;

        if (_currentAmmo <= 0)
        {
            TryAutoReload();
            return;
        }

        Fire();
    }

    private void Fire()
    {
        _nextFireTime = Time.time + fireRate;
        _currentAmmo--;
        OnAmmoChanged?.Invoke();

        // Effects
        PlayAnimation("Fire");
        AudioClip shotClip = fireClips != null && fireClips.Length > 0
            ? fireClips[Random.Range(0, fireClips.Length)]
            : fireClip;
        PlaySound(shotClip);
        if (shotTailClips != null && shotTailClips.Length > 0)
            StartCoroutine(PlayShotTail());
        if (muzzleFlashFX) muzzleFlashFX.Play();

        // Apply recoil
        ApplyRecoil();

        // Raycast
        Vector3 spread = CalculateSpread();
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward + spread);

        Vector3 trailStart = muzzlePoint != null ? muzzlePoint.position : playerCamera.transform.position;
        Vector3 trailEnd = trailStart + ray.direction.normalized * range;
        if (Physics.Raycast(ray, out RaycastHit hit, range))
        {
            OnHit(hit);
            trailEnd = hit.point;
        }

        FPSBulletTrail.SpawnHitscan(trailStart, trailEnd);
    }

    private Vector3 CalculateSpread()
    {
        float spread = baseSpread + _currentSpreadBloom;

        // Worse spread while sprinting or midair
        if (_fpsController != null)
        {
            if (_fpsController.IsSprinting)   spread *= sprintSpreadMulti;
            if (!_fpsController.IsGrounded)    spread *= 2f;
        }

        return new Vector3(
            Random.Range(-spread, spread),
            Random.Range(-spread, spread),
            0f
        );
    }

    private void OnHit(RaycastHit hit)
    {
        // Ignore self / player
        if (_fpsController != null && hit.collider.transform.IsChildOf(_fpsController.transform))
            return;

        // Damage
        IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
        FPSHeadshotHitbox headshot = hit.collider.GetComponentInParent<FPSHeadshotHitbox>();
        if (headshot != null)
            headshot.ApplyDamage(damage, hit.point, hit.normal);
        else if (hit.collider.GetComponentInParent<FPSEnemy>() is FPSEnemy enemy)
            enemy.TakeDamage(damage * enemy.GetDamageMultiplierAt(hit.point), hit.point, hit.normal);
        else
            damageable?.TakeDamage(damage, hit.point, hit.normal);

        // Rigidbody push
        Rigidbody rb = hit.collider.attachedRigidbody;
        if (rb != null) rb.AddForceAtPosition(-hit.normal * damage * 0.5f, hit.point, ForceMode.Impulse);

        // Bullet hole decal
        SpawnBulletHole(hit);
    }

    private void SpawnBulletHole(RaycastHit hit)
    {
        if (bulletHolePrefab == null) return;

        GameObject hole = Instantiate(
            bulletHolePrefab,
            hit.point + hit.normal * 0.005f,
            Quaternion.LookRotation(-hit.normal)
        );
        if (hit.collider != null && hit.collider.attachedRigidbody != null)
            hole.transform.SetParent(hit.collider.transform, true);

        Destroy(hole, bulletHoleLifetime);
    }

    // ── Recoil ───────────────────────────────────────────────────────────────
    private void ApplyRecoil()
    {
        // 1. Camera View Kick
        float yawKick  = Random.Range(-recoilY, recoilY);
        float rollKick = Random.Range(-recoilY * 0.4f, recoilY * 0.4f);

        // Add to elastic camera recoil target
        _targetCameraRecoil += new Vector3(recoilX, yawKick, rollKick);

        // Permanent view shift (requires mouse pull-down to compensate)
        if (_fpsController != null && permanentKickRatio > 0f)
        {
            _fpsController.AddViewKick(Mathf.Abs(recoilX) * permanentKickRatio, yawKick * permanentKickRatio);
        }

        // 2. Weapon Transform Procedural Kick (Gun Kick)
        if (enableWeaponKick)
        {
            _targetWeaponPosRecoil += new Vector3(
                Random.Range(-kickSideX, kickSideX),
                kickUpY,
                -kickBackZ
            );

            _targetWeaponRotRecoil += new Vector3(
                -kickRotX,
                Random.Range(-kickRotY, kickRotY),
                Random.Range(-kickRotZ, kickRotZ)
            );
        }

        // 3. Dynamic Spread Bloom
        _currentSpreadBloom = Mathf.Min(_currentSpreadBloom + spreadPerShot, Mathf.Max(0f, maxSpread - baseSpread));
    }

    private void HandleRecoilReturn()
    {
        // Camera recoil spring recovery
        _targetCameraRecoil  = Vector3.Lerp(_targetCameraRecoil, Vector3.zero, recoilReturnSpeed * Time.deltaTime);
        _currentCameraRecoil = Vector3.Slerp(_currentCameraRecoil, _targetCameraRecoil, cameraRecoilSnappiness * Time.deltaTime);

        if (_fpsController != null)
        {
            _fpsController.SetCameraRecoilOffset(_currentCameraRecoil);
        }

        // Weapon kick recovery
        if (enableWeaponKick)
        {
            _targetWeaponPosRecoil  = Vector3.Lerp(_targetWeaponPosRecoil, Vector3.zero, weaponRecoilReturn * Time.deltaTime);
            _targetWeaponRotRecoil  = Vector3.Lerp(_targetWeaponRotRecoil, Vector3.zero, weaponRecoilReturn * Time.deltaTime);

            _currentWeaponPosRecoil = Vector3.Lerp(_currentWeaponPosRecoil, _targetWeaponPosRecoil, weaponRecoilSnappiness * Time.deltaTime);
            _currentWeaponRotRecoil = Vector3.Lerp(_currentWeaponRotRecoil, _targetWeaponRotRecoil, weaponRecoilSnappiness * Time.deltaTime);
        }

        // Dynamic spread bloom recovery
        _currentSpreadBloom = Mathf.MoveTowards(_currentSpreadBloom, 0f, spreadRecoverySpeed * Time.deltaTime);
    }

    // ── Reload ───────────────────────────────────────────────────────────────
    private void HandleReloadKey()
    {
        // Keyboard R is bound in the .inputactions if you add a Reload action,
        // but a direct keyboard check is also fine here as a fallback.
        if (Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
            TryReload();
    }

    private void TryAutoReload()
    {
        PlaySound(emptyClip);
        if (_reserveAmmo > 0)
            TryReload();
    }

    public void TryReload()
    {
        if (_isReloading) return;
        if (_currentAmmo >= magazineSize) return;
        if (_reserveAmmo <= 0) return;

        StartCoroutine(ReloadRoutine());
    }

    private IEnumerator ReloadRoutine()
    {
        _isReloading = true;
        PlayAnimation("Reload");
        if (reloadSequenceClips == null || reloadSequenceClips.Length == 0)
            PlaySound(reloadClip);
        else
            StartCoroutine(PlayReloadSequence());

        yield return new WaitForSeconds(reloadTime);

        // Calculate how many rounds we can add
        int needed   = magazineSize - _currentAmmo;
        int transfer = Mathf.Min(needed, _reserveAmmo);

        _currentAmmo += transfer;
        _reserveAmmo -= transfer;

        _isReloading = false;
        PlayAnimation("Idle");
        OnAmmoChanged?.Invoke();
    }

    private IEnumerator PlayShotTail()
    {
        yield return new WaitForSeconds(shotTailDelay);
        if (audioSource == null || shotTailClips == null || shotTailClips.Length == 0) yield break;
        AudioClip clip = shotTailClips[Random.Range(0, shotTailClips.Length)];
        if (clip != null) audioSource.PlayOneShot(clip, shotTailVolume);
    }

    private IEnumerator PlayReloadSequence()
    {
        foreach (AudioClip clip in reloadSequenceClips)
        {
            if (clip == null) continue;
            PlaySound(clip);
            yield return new WaitForSeconds(clip.length);
        }
    }

    /// <summary>Add rounds to reserve (e.g. from pickup).</summary>
    public void AddAmmo(int amount)
    {
        _reserveAmmo = Mathf.Min(_reserveAmmo + amount, maxReserveAmmo);
        OnAmmoChanged?.Invoke();
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    private void PlayAnimation(string triggerName)
    {
        if (weaponAnimator == null) return;
        weaponAnimator.ResetTrigger("Fire");
        weaponAnimator.ResetTrigger("Reload");
        weaponAnimator.ResetTrigger("Idle");
        weaponAnimator.ResetTrigger("Draw");
        weaponAnimator.SetTrigger(triggerName);
    }

    private void PlaySound(AudioClip clip)
    {
        if (audioSource == null || clip == null) return;
        audioSource.PlayOneShot(clip);
    }
}
