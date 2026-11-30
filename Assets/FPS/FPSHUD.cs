using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// FPS HUD — Crosshair, Ammo Counter, Reload Indicator, and Speed/State Debug.
///
/// Setup:
///   1. Attach to a Canvas (Screen Space – Overlay).
///   2. Assign references in the Inspector.
///   3. Point weaponManager to your FPSWeaponManager.
/// </summary>
public class FPSHUD : MonoBehaviour
{
    [Header("Crosshair")]
    [SerializeField] private RectTransform crosshairRoot;
    [Tooltip("Base distance of crosshair lines from center (pixels).")]
    [SerializeField] private float baseCrosshairSize         = 24f;
    [SerializeField] private float crosshairSpreadMultiplier = 25f;
    [Tooltip("Bloom expansion multiplier for weapon firing spread.")]
    [SerializeField] private float weaponSpreadMultiplier    = 800f;
    [SerializeField] private float crosshairSmoothSpeed      = 12f;

    [Header("Crosshair Bars (Auto-resolved if empty)")]
    [SerializeField] private RectTransform topBar;
    [SerializeField] private RectTransform bottomBar;
    [SerializeField] private RectTransform leftBar;
    [SerializeField] private RectTransform rightBar;
    [SerializeField] private RectTransform centerDot;

    [Header("Ammo")]
    [SerializeField] private TextMeshProUGUI ammoText;          // "30 / 150"
    [SerializeField] private TextMeshProUGUI reloadPromptText;  // "RELOADING..."
    [SerializeField] private Image           ammoBarFill;       // optional fill bar

    [Header("Hit Marker")]
    [SerializeField] private Image hitMarkerImage;
    [SerializeField] private float hitMarkerDuration = 0.1f;

    [Header("Health")]
    [Tooltip("HP bar fill Image (fill method = Horizontal). Auto-generated under this canvas if null.")]
    [SerializeField] private Image hpBarFill;
    [Tooltip("HP text label. Auto-generated if null.")]
    [SerializeField] private TextMeshProUGUI hpText;
    [Tooltip("Damage flash overlay (full-screen red Image). Auto-generated if null.")]
    [SerializeField] private Image damageFlashImage;
    [SerializeField] private float damageFlashDuration = 0.4f;
    [Tooltip("'YOU DIED' overlay text. Auto-generated if null.")]
    [SerializeField] private TextMeshProUGUI deathText;

    [Header("References")]
    [SerializeField] private FPSWeaponManager weaponManager;
    [SerializeField] private FPSController    fpsController;

    // ── Private ───────────────────────────────────────────────────────────────
    private float _hitMarkerTimer;
    private float _targetCrosshairSize;
    private float _currentCrosshairSize;
    private float _flashAlpha;

    private PlayerHealth _playerHealth;

    private static FPSHUD _instance;
    public static FPSHUD Instance => _instance;

    // ── Unity Lifecycle ───────────────────────────────────────────────────────
    private void Awake()
    {
        _instance = this;
    }

    private void Start()
    {
        if (reloadPromptText) reloadPromptText.gameObject.SetActive(false);
        if (hitMarkerImage)   hitMarkerImage.enabled = false;

        // Auto-resolve crosshair bar child transforms if not manually assigned
        if (crosshairRoot != null)
        {
            if (topBar == null)    topBar    = crosshairRoot.Find("Top")    as RectTransform;
            if (bottomBar == null) bottomBar = crosshairRoot.Find("Bottom") as RectTransform;
            if (leftBar == null)   leftBar   = crosshairRoot.Find("Left")   as RectTransform;
            if (rightBar == null)  rightBar  = crosshairRoot.Find("Right")  as RectTransform;
            if (centerDot == null) centerDot = crosshairRoot.Find("Dot")    as RectTransform;
        }

        SubscribeToWeaponEvents();

        // ── Player Health ─────────────────────────────────────────────────
        // Resolve PlayerHealth from the controller (auto-add if missing)
        if (fpsController != null)
        {
            _playerHealth = fpsController.GetComponentInParent<PlayerHealth>();
            if (_playerHealth == null)
                _playerHealth = fpsController.gameObject.AddComponent<PlayerHealth>();
        }
        else
        {
            _playerHealth = FindFirstObjectByType<PlayerHealth>();
        }

        if (_playerHealth != null)
        {
            _playerHealth.OnDamaged.AddListener(ShowDamageFlash);
            _playerHealth.OnHealthChanged.AddListener(OnHealthChanged);
            _playerHealth.OnDeath.AddListener(ShowDeathOverlay);
        }

        // Auto-generate health UI if not assigned in the Inspector
        if (hpBarFill == null || hpText == null || damageFlashImage == null || deathText == null)
            GenerateHealthUI();

        UpdateHealthDisplay();
    }

    private void Update()
    {
        UpdateCrosshair();
        UpdateHitMarker();
        UpdateAmmoDisplay();
        UpdateReloadPrompt();
        FadeDamageFlash();
        UpdateHealthDisplay(); // keeps bar fresh (e.g. delayed regen)
    }

    // ── Crosshair ─────────────────────────────────────────────────────────────
    private void UpdateCrosshair()
    {
        if (crosshairRoot == null) return;

        // Base idle size
        _targetCrosshairSize = baseCrosshairSize;

        // Movement spread bloom
        if (fpsController != null)
        {
            float speed = fpsController.CurrentSpeed;
            if (fpsController.IsSprinting)
            {
                _targetCrosshairSize += crosshairSpreadMultiplier * 1.6f;
            }
            else if (speed > 0.1f)
            {
                _targetCrosshairSize += (speed / 5f) * crosshairSpreadMultiplier * 0.7f;
            }

            if (!fpsController.IsGrounded)
            {
                _targetCrosshairSize += crosshairSpreadMultiplier * 1.0f;
            }
        }

        // Weapon firing spread bloom
        FPSWeapon currentWeapon = weaponManager ? weaponManager.CurrentWeapon : null;
        if (currentWeapon != null)
        {
            float bloom = Mathf.Max(0f, currentWeapon.CurrentSpread - currentWeapon.BaseSpread);
            _targetCrosshairSize += bloom * weaponSpreadMultiplier;
        }

        // Smoothly interpolate size
        _currentCrosshairSize = Mathf.Lerp(
            _currentCrosshairSize, _targetCrosshairSize, crosshairSmoothSpeed * Time.deltaTime
        );

        crosshairRoot.sizeDelta = Vector2.one * _currentCrosshairSize;

        // Dynamically offset the 4 crosshair lines (keeps lines crisp without scaling blur)
        float half = _currentCrosshairSize * 0.5f;
        if (topBar != null)    topBar.anchoredPosition    = new Vector2(0f, half);
        if (bottomBar != null) bottomBar.anchoredPosition = new Vector2(0f, -half);
        if (leftBar != null)   leftBar.anchoredPosition   = new Vector2(-half, 0f);
        if (rightBar != null)  rightBar.anchoredPosition  = new Vector2(half, 0f);
    }

    // ── Hit Marker ────────────────────────────────────────────────────────────
    /// <summary>Call this from FPSWeapon when a hit lands on a damageable.</summary>
    public void ShowHitMarker()
    {
        if (hitMarkerImage == null) return;
        hitMarkerImage.enabled = true;
        _hitMarkerTimer = hitMarkerDuration;
    }

    private void UpdateHitMarker()
    {
        if (!hitMarkerImage || !hitMarkerImage.enabled) return;
        _hitMarkerTimer -= Time.deltaTime;
        if (_hitMarkerTimer <= 0f)
            hitMarkerImage.enabled = false;
    }

    // ── Ammo ──────────────────────────────────────────────────────────────────
    private void UpdateAmmoDisplay()
    {
        FPSWeapon w = weaponManager ? weaponManager.CurrentWeapon : null;
        if (w == null) return;

        if (ammoText)
            ammoText.text = $"<size=40%><color=#90A0B5>{w.WeaponName.ToUpper()}</color></size>\n{w.CurrentAmmo} <size=60%>/ {w.ReserveAmmo}</size>";

        if (ammoBarFill)
            ammoBarFill.fillAmount = (float)w.CurrentAmmo / w.MagazineSize;
    }

    private void UpdateReloadPrompt()
    {
        FPSWeapon w = weaponManager ? weaponManager.CurrentWeapon : null;
        if (reloadPromptText == null || w == null) return;
        reloadPromptText.gameObject.SetActive(w.IsReloading);
    }

    // ── Health UI ────────────────────────────────────────────────────────────
    /// <summary>Triggers the red damage flash overlay (called by PlayerHealth).</summary>
    public void ShowDamageFlash()
    {
        if (damageFlashImage == null) return;
        _flashAlpha = 0.55f;
    }

    /// <summary>Shows the 'YOU DIED' overlay (called by PlayerHealth).</summary>
    public void ShowDeathOverlay()
    {
        if (deathText != null) deathText.gameObject.SetActive(true);
    }

    private void OnHealthChanged(float health) => UpdateHealthDisplay();

    private void UpdateHealthDisplay()
    {
        if (_playerHealth == null) return;

        float health = _playerHealth.CurrentHealth;
        float max    = _playerHealth.MaxHealth;
        float frac   = max > 0f ? Mathf.Clamp01(health / max) : 0f;

        if (hpBarFill != null)
        {
            hpBarFill.fillAmount = frac;
            // Color lerp: red (0) → yellow (0.5) → green (1)
            Color c;
            if (frac < 0.5f) c = Color.Lerp(new Color(0.85f, 0.15f, 0.15f), new Color(0.95f, 0.75f, 0.1f), frac * 2f);
            else             c = Color.Lerp(new Color(0.95f, 0.75f, 0.1f), new Color(0.25f, 0.85f, 0.3f), (frac - 0.5f) * 2f);
            hpBarFill.color = c;
        }

        if (hpText != null)
            hpText.text = $"{Mathf.CeilToInt(health)} <size=70%>/ {Mathf.CeilToInt(max)}</size>";
    }

    private void FadeDamageFlash()
    {
        if (_flashAlpha <= 0f || damageFlashImage == null) return;
        _flashAlpha = Mathf.MoveTowards(_flashAlpha, 0f, Time.deltaTime / damageFlashDuration);
        Color c = damageFlashImage.color;
        c.a = _flashAlpha;
        damageFlashImage.color = c;
    }

    /// <summary>
    /// Auto-generates the health bar, damage flash and death overlay under this canvas
    /// so the HUD works out of the box even without Inspector wiring.
    /// </summary>
    private void GenerateHealthUI()
    {
        // Damage flash (full-screen, behind everything)
        if (damageFlashImage == null)
        {
            GameObject go = new GameObject("DamageFlash", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = new Color(1f, 0.1f, 0.1f, 0f);
            img.raycastTarget = false;
            damageFlashImage = img;
        }

        // HP bar (bottom-left)
        if (hpBarFill == null)
        {
            GameObject panel = new GameObject("HealthPanel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(transform, false);
            var prt = panel.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0f, 0f);
            prt.anchorMax = new Vector2(0f, 0f);
            prt.pivot     = new Vector2(0f, 0f);
            prt.anchoredPosition = new Vector2(40, 40);
            prt.sizeDelta = new Vector2(280, 60);
            var bg = panel.GetComponent<Image>();
            bg.color = new Color(0.08f, 0.1f, 0.14f, 0.85f);
            bg.raycastTarget = false;

            GameObject fillGo = new GameObject("HPFill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(panel.transform, false);
            var frt = fillGo.GetComponent<RectTransform>();
            frt.anchorMin = new Vector2(0f, 0f);
            frt.anchorMax = new Vector2(1f, 1f);
            frt.offsetMin = new Vector2(4, 4);
            frt.offsetMax = new Vector2(-4, -4);
            var fill = fillGo.GetComponent<Image>();
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = 0;
            fill.fillAmount = 1f;
            fill.color = new Color(0.25f, 0.85f, 0.3f);
            fill.raycastTarget = false;
            hpBarFill = fill;
        }

        // HP text (centered over the bar)
        if (hpText == null)
        {
            GameObject go = new GameObject("HPText", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot     = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(180, 48);
            rt.sizeDelta = new Vector2(200, 44);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = "100 <size=70%>/ 100</size>";
            tmp.fontSize = 34;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.font = TMP_Settings.defaultFontAsset;
            tmp.raycastTarget = false;
            hpText = tmp;
        }

        // Death overlay (centered)
        if (deathText == null)
        {
            GameObject go = new GameObject("DeathText", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot     = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(600, 100);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = "<b>YOU DIED</b>";
            tmp.fontSize = 72;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.2f, 0.2f);
            tmp.font = TMP_Settings.defaultFontAsset;
            tmp.raycastTarget = false;
            go.SetActive(false);
            deathText = tmp;
        }
    }

    // ── Event Subscription ────────────────────────────────────────────────────
    private void SubscribeToWeaponEvents()
    {
        if (weaponManager == null) return;
        FPSWeapon w = weaponManager.CurrentWeapon;
        if (w != null) w.OnAmmoChanged += OnAmmoChanged;
    }

    private void OnAmmoChanged() => UpdateAmmoDisplay();
}
