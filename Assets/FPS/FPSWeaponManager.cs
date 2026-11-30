using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// FPS Weapon Manager — instantiates weapon prefabs into the WeaponHolder and handles switching.
///
/// Setup:
///   1. Attach to the Player root (same object as FPSController).
///   2. Assign weapon prefabs (with FPSWeapon component) to the 'weaponPrefabs' list.
///   3. Drag your InputSystem_Actions.inputactions asset into the 'inputActions' field.
///   4. FPSController.WeaponHolder is used automatically as the parent.
/// </summary>
public class FPSWeaponManager : MonoBehaviour
{
    [Header("Weapon Prefabs")]
    [Tooltip("Assign FPSWeapon prefabs here. They are instantiated into the WeaponHolder at runtime.")]
    [SerializeField] private List<GameObject> weaponPrefabs = new();
    [SerializeField] private int              startingWeaponIndex = 0;

    [Header("Switching")]
    [SerializeField] private float switchCooldown = 0.3f;

    // ── Private State ────────────────────────────────────────────────────────
    private readonly List<FPSWeapon> _spawnedWeapons = new();
    private int   _currentIndex = -1;
    private float _lastSwitchTime;

    private FPSController _fpsController;
    private Transform     _weaponHolder;

    // ── Input Actions ────────────────────────────────────────────────────────
    [Header("Input")]
    [SerializeField] private InputActionAsset inputActions;

    private InputAction _previousAction;
    private InputAction _nextAction;

    // ── Public Properties ────────────────────────────────────────────────────
    public FPSWeapon CurrentWeapon => (_currentIndex >= 0 && _currentIndex < _spawnedWeapons.Count)
        ? _spawnedWeapons[_currentIndex]
        : null;
    public int WeaponCount => _spawnedWeapons.Count;

    // ── Unity Lifecycle ──────────────────────────────────────────────────────
    private void Awake()
    {
        _fpsController = GetComponent<FPSController>();
        _weaponHolder  = _fpsController != null
            ? _fpsController.WeaponHolder
            : transform;

        var map         = inputActions.FindActionMap("Player", throwIfNotFound: true);
        _previousAction = map.FindAction("Previous", throwIfNotFound: true);
        _nextAction     = map.FindAction("Next",     throwIfNotFound: true);
    }

    private void OnEnable()
    {
        _previousAction.Enable();
        _nextAction.Enable();
        _previousAction.performed += OnPrevious;
        _nextAction.performed     += OnNext;
    }

    private void OnDisable()
    {
        _previousAction.performed -= OnPrevious;
        _nextAction.performed     -= OnNext;
        _previousAction.Disable();
        _nextAction.Disable();
    }

    private void Start()
    {
        // Instantiate all prefabs into the holder, start hidden
        foreach (var prefab in weaponPrefabs)
        {
            if (prefab == null) continue;

            GameObject instance = Instantiate(prefab, _weaponHolder);
            ResetLocalTransform(instance.transform);

            FPSWeapon weapon = instance.GetComponent<FPSWeapon>();
            if (weapon == null)
            {
                Debug.LogWarning($"[FPSWeaponManager] Prefab '{prefab.name}' has no FPSWeapon component — skipped.", this);
                Destroy(instance);
                continue;
            }

            instance.SetActive(false);
            _spawnedWeapons.Add(weapon);
        }

        if (_spawnedWeapons.Count > 0)
            EquipWeapon(Mathf.Clamp(startingWeaponIndex, 0, _spawnedWeapons.Count - 1));
        else
            Debug.LogWarning("[FPSWeaponManager] No valid weapon prefabs assigned.", this);
    }

    private void Update()
    {
        HandleScrollSwitch();
    }

    // ── Input Callbacks ──────────────────────────────────────────────────────
    private void OnPrevious(InputAction.CallbackContext ctx)
    {
        if (Time.time - _lastSwitchTime < switchCooldown) return;
        if (_spawnedWeapons.Count == 0) return;
        SwitchWeapon((_currentIndex - 1 + _spawnedWeapons.Count) % _spawnedWeapons.Count);
    }

    private void OnNext(InputAction.CallbackContext ctx)
    {
        if (Time.time - _lastSwitchTime < switchCooldown) return;
        if (_spawnedWeapons.Count == 0) return;
        SwitchWeapon((_currentIndex + 1) % _spawnedWeapons.Count);
    }

    // ── Switching ────────────────────────────────────────────────────────────
    private void HandleScrollSwitch()
    {
        if (Mouse.current == null) return;
        float scroll = Mouse.current.scroll.ReadValue().y;
        if (Mathf.Approximately(scroll, 0f)) return;
        if (Time.time - _lastSwitchTime < switchCooldown) return;
        if (_spawnedWeapons.Count == 0) return;

        int dir = scroll > 0f ? -1 : 1;
        SwitchWeapon((_currentIndex + dir + _spawnedWeapons.Count) % _spawnedWeapons.Count);
    }

    public void SwitchWeapon(int index)
    {
        if (index == _currentIndex || index < 0 || index >= _spawnedWeapons.Count) return;

        // Deactivate current
        if (_currentIndex >= 0)
            _spawnedWeapons[_currentIndex].gameObject.SetActive(false);

        _currentIndex   = index;
        _lastSwitchTime = Time.time;

        _spawnedWeapons[_currentIndex].gameObject.SetActive(true);
    }

    public void EquipWeapon(int index) => SwitchWeapon(index);

    /// <summary>
    /// Instantiate a weapon prefab at runtime (e.g. picked up from the world)
    /// and add it to the inventory. Pass switchToNew = true to immediately equip it.
    /// </summary>
    public FPSWeapon AddWeaponPrefab(GameObject prefab, bool switchToNew = true)
    {
        if (prefab == null) return null;

        GameObject instance = Instantiate(prefab, _weaponHolder);
        ResetLocalTransform(instance.transform);

        FPSWeapon weapon = instance.GetComponent<FPSWeapon>();
        if (weapon == null)
        {
            Debug.LogWarning($"[FPSWeaponManager] AddWeaponPrefab: '{prefab.name}' has no FPSWeapon component.", this);
            Destroy(instance);
            return null;
        }

        instance.SetActive(false);
        _spawnedWeapons.Add(weapon);

        if (switchToNew)
            SwitchWeapon(_spawnedWeapons.Count - 1);

        return weapon;
    }

    // ── Helpers ──────────────────────────────────────────────────────────────
    /// <summary>Reset position/rotation/scale of a spawned weapon to sit flush in the holder.</summary>
    private static void ResetLocalTransform(Transform t)
    {
        t.localPosition = Vector3.zero;
        t.localRotation = Quaternion.identity;
        t.localScale    = Vector3.one;
    }
}

