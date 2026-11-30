using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// AI States for the hostile NPC.
/// </summary>
public enum EnemyState
{
    Idle,       // Waiting at waypoint or resting
    Patrol,     // Moving along patrol route or wandering
    Chase,      // Pursuing detected player
    Search,     // Sweeping search points around last known position
    Alert,      // Cooldown after search — NPC is suspicious but gives up
    Attack,     // In range and engaging the player
    Dead        // Defeated
}

/// <summary>
/// Patrol modes available for the NPC.
/// </summary>
public enum PatrolType
{
    Stationary, // Stays in place until player is detected
    Waypoints,  // Cycles through assigned Transform waypoints
    Wander      // Randomly wanders around its spawn point
}

/// <summary>
/// Waypoint traversal patterns.
/// </summary>
public enum WaypointLoopType
{
    Loop,       // 0 -> 1 -> 2 -> 0 -> ...
    PingPong,   // 0 -> 1 -> 2 -> 1 -> 0 -> ...
    Random      // Pick a random waypoint next
}

/// <summary>
/// Hostile NPC Controller — NavMeshAgent-driven movement for hostile AI.
/// Handles detection (raycast & distance), chase, patrol, and interactions
/// (hostile attack & player stealth/loot interaction via IInteractable).
/// Implements IDamageable for combat and IInteractable for player interactions.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(NavMeshAgent))]
public class FPSEnemy : MonoBehaviour, IDamageable, IInteractable
{
    // ── AI General Configuration ─────────────────────────────────────────────
    [Header("Hostile AI Config")]
    [Tooltip("If false, acts as a passive practice dummy (only takes damage). If true, hostile AI logic is active.")]
    [SerializeField] private bool isHostile = true;
    [SerializeField] private EnemyState startState = EnemyState.Idle;

    // ── NavMesh Agent Movement ───────────────────────────────────────────────
    [Header("NavMesh Agent Movement")]
    [Tooltip("Reference to the NavMeshAgent. Auto-assigned in Awake if left empty.")]
    [SerializeField] private NavMeshAgent navAgent;
    [Tooltip("Angular turning speed for NavMeshAgent (degrees per second).")]
    [SerializeField] private float angularSpeed = 360f;
    [Tooltip("Acceleration of the NavMeshAgent.")]
    [SerializeField] private float acceleration = 14f;
    [Tooltip("NavMeshAgent obstacle avoidance radius.")]
    [SerializeField] private float agentRadius = 0.45f;
    [Tooltip("NavMeshAgent height.")]
    [SerializeField] private float agentHeight = 2.0f;
    [Tooltip("NavMesh area mask defining walkable surfaces.")]
    [SerializeField] private int agentAreaMask = NavMesh.AllAreas;
    [Tooltip("How frequently (in seconds) the agent recalculates its chase path to follow the moving player.")]
    [SerializeField] private float pathUpdateInterval = 0.15f;
    [Tooltip("Automatically snaps the agent to the nearest valid NavMesh position on spawn if slightly off-mesh.")]
    [SerializeField] private bool autoSnapToNavMesh = true;

    // ── Movement Speeds ──────────────────────────────────────────────────────
    [Header("Movement Speeds")]
    [Tooltip("Movement speed while chasing the player.")]
    [SerializeField] private float chaseSpeed = 5.5f;
    [Tooltip("Movement speed while patrolling or wandering.")]
    [SerializeField] private float patrolSpeed = 2.5f;
    [Tooltip("Manual rotation speed used during close-range attack facing and search scanning.")]
    [SerializeField] private float manualRotationSpeed = 8.0f;
    [Tooltip("Stopping distance from destination for the NavMeshAgent.")]
    [SerializeField] private float stoppingDistance = 1.8f;

    // ── Detection (Raycast & Distance) ────────────────────────────────────────
    [Header("Detection (Raycast & Distance)")]
    [Tooltip("Target to detect and pursue. Auto-finds player if left unassigned.")]
    [SerializeField] private Transform playerTarget;
    [Tooltip("Maximum sight distance within which the NPC can spot the player.")]
    [SerializeField] private float detectionRadius = 16f;
    [Tooltip("Field of view cone angle in degrees (e.g. 110 = 55 degrees left and right).")]
    [SerializeField] private float fieldOfViewAngle = 110f;
    [Tooltip("360-degree close proximity / hearing radius. Detects player even behind the enemy.")]
    [SerializeField] private float closeDetectRadius = 3.5f;
    [Tooltip("Multiplies hearing radius when player is crouching (makes stealth easier).")]
    [SerializeField] private float crouchDetectionMultiplier = 0.5f;
    [Tooltip("Multiplies hearing radius when player is sprinting (makes enemy alert quicker).")]
    [SerializeField] private float sprintDetectionMultiplier = 1.6f;
    [Tooltip("Height offset of enemy eyes from pivot for line-of-sight raycasts.")]
    [SerializeField] private Vector3 eyeOffset = new Vector3(0f, 1.6f, 0f);
    [Tooltip("Target offset on the player (torso/chest level).")]
    [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.1f, 0f);
    [Tooltip("Layers that block line of sight (e.g. walls, obstacles, environment).")]
    [SerializeField] private LayerMask sightMask = ~0;
    [Tooltip("How long to investigate last known position after losing sight before returning to patrol.")]
    [SerializeField] private float searchDuration = 4.0f;

    // ── Search Behaviour ─────────────────────────────────────────────────────
    [Header("Search Behaviour")]
    [Tooltip("Number of random search points the NPC visits around the last known position.")]
    [SerializeField] private int searchPointCount = 3;
    [Tooltip("Radius (metres) around the last known player position to generate search sweep points.")]
    [SerializeField] private float searchRadius = 6f;
    [Tooltip("Seconds the NPC scans (spins) at each search point before moving to the next.")]
    [SerializeField] private float scanTimeAtPoint = 1.8f;
    [Tooltip("Spin speed in degrees per second while scanning a search point.")]
    [SerializeField] private float scanRotateSpeed = 90f;
    [Tooltip("Movement speed while sweeping search points (slightly faster than normal patrol).")]
    [SerializeField] private float searchSpeed = 3.2f;
    [Tooltip("Optional audio clip played when the NPC begins a search sweep.")]
    [SerializeField] private AudioClip searchClip;
    [Tooltip("Optional audio clip played when the NPC gives up and returns to patrol.")]
    [SerializeField] private AudioClip suspicionClearClip;

    // ── Alert / Cooldown ─────────────────────────────────────────────────────
    [Header("Alert Cooldown")]
    [Tooltip("After exhausting all search points the NPC enters Alert — still suspicious but disengaging.")]
    [SerializeField] private float alertDuration = 3.5f;
    [Tooltip("Detection radius is expanded by this multiplier while in Alert state (heightened awareness).")]
    [SerializeField] private float alertDetectionMultiplier = 1.35f;

    // ── Patrol ───────────────────────────────────────────────────────────────
    [Header("Patrol")]
    [SerializeField] private PatrolType patrolType = PatrolType.Wander;
    [Tooltip("Waypoints for patrol route. Used if patrolType is set to Waypoints.")]
    [SerializeField] private Transform[] waypoints = new Transform[0];
    [SerializeField] private WaypointLoopType waypointLoopType = WaypointLoopType.Loop;
    [Tooltip("Time in seconds to wait/pause at each waypoint before moving to the next.")]
    [SerializeField] private float patrolWaitTime = 2.5f;
    [Tooltip("Distance threshold to consider a waypoint reached.")]
    [SerializeField] private float waypointTolerance = 1.2f;
    [Tooltip("Radius around spawn point to wander within when patrolType is Wander.")]
    [SerializeField] private float wanderRadius = 8.0f;

    // ── Hostile Interaction (Attack) ─────────────────────────────────────────
    [Header("Hostile Interaction (Melee Attack)")]
    [Tooltip("Distance from player at which the NPC uses its melee attack.")]
    [SerializeField] private float attackRange = 2.0f;
    [Tooltip("Damage dealt to player per melee strike/hit.")]
    [SerializeField] private float attackDamage = 20f;
    [Tooltip("Seconds between melee attacks (attack cooldown).")]
    [SerializeField] private float attackRate = 1.2f;
    [Tooltip("Optional hit/attack visual effect spawned during melee attack.")]
    [SerializeField] private GameObject attackEffectPrefab;

    // ── Ranged Attack (Projectile Gun) ───────────────────────────────────────
    [Header("Ranged Attack (Projectile Gun)")]
    [Tooltip("Enable the enemy's projectile gun. Fires physical projectiles at the player.")]
    [SerializeField] private bool enableRangedAttack = true;
    [Tooltip("Maximum distance at which the enemy will fire its projectile gun.")]
    [SerializeField] private float rangedRange = 15f;
    [Tooltip("Damage dealt per projectile hit.")]
    [SerializeField] private float rangedDamage = 15f;
    [Tooltip("Seconds between projectile shots (fire cooldown).")]
    [SerializeField] private float rangedFireRate = 0.85f;
    [Tooltip("Projectile speed in meters per second.")]
    [SerializeField] private float projectileSpeed = 24f;
    [Tooltip("Seconds before a projectile self-destructs.")]
    [SerializeField] private float projectileLifetime = 2.5f;
    [Tooltip("Muzzle spawn point relative to the enemy root (torso/gun height).")]
    [SerializeField] private Vector3 muzzleOffset = new Vector3(0f, 1.4f, 0.35f);
    [Tooltip("Optional custom projectile prefab. If null, a glowing sphere is generated at runtime.")]
    [SerializeField] private GameObject projectilePrefab;
    [Tooltip("Optional impact effect spawned when the enemy's projectile hits.")]
    [SerializeField] private GameObject projectileImpactPrefab;
    [Tooltip("Optional gunshot audio clip.")]
    [SerializeField] private AudioClip gunshotClip;

    // ── Weapon Holding & Mechanics ───────────────────────────────────────────
    [Header("Enemy Weapon (Same as Player)")]
    [Tooltip("Weapon prefab held by the enemy (e.g. Pistol, Rifle). If left unassigned, auto-loads Pistol/Weapon prefab.")]
    [SerializeField] private GameObject weaponPrefab;
    [Tooltip("Weapon holder transform on the enemy. Auto-created if null.")]
    [SerializeField] private Transform weaponHolder;
    [Tooltip("Local offset for the weapon holder (hands/hip position).")]
    [SerializeField] private Vector3 weaponHolderOffset = new Vector3(0.35f, 1.25f, 0.4f);
    [Tooltip("Enable procedural gun recoil kick on the enemy's weapon.")]
    [SerializeField] private bool enableWeaponKick = true;
    [SerializeField] private float kickBackZ = 0.045f;
    [SerializeField] private float kickUpY = 0.015f;
    [SerializeField] private float kickRotX = 4f;
    [SerializeField] private float weaponRecoilReturn = 12f;

    [Header("Weapon Magazine & Reload")]
    [Tooltip("Number of shots before the enemy must reload.")]
    [SerializeField] private int magazineSize = 12;
    [Tooltip("Seconds required to reload.")]
    [SerializeField] private float reloadTime = 2.0f;
    [Tooltip("Sound played when enemy reloads.")]
    [SerializeField] private AudioClip reloadClip;

    // ── Player Interaction (IInteractable) ────────────────────────────────────
    [Header("Player Interaction (IInteractable)")]
    [Tooltip("Allow player to perform a silent takedown [E] from behind when undetected.")]
    [SerializeField] private bool allowStealthTakedown = true;
    [SerializeField] private float stealthTakedownRange = 2.2f;
    [Tooltip("Allow player to search / loot corpse [E] after enemy is defeated.")]
    [SerializeField] private bool allowLooting = true;
    [SerializeField] private int lootAmmoAmount = 30;
    [SerializeField] private string lootItemId = "";
    [SerializeField] private string lootItemDisplayName = "Supplies";
    [SerializeField] private Sprite lootItemIcon;
    [SerializeField] private int lootItemQuantity = 1;

    // ── Health & Death ───────────────────────────────────────────────────────
    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    [Header("Death")]
    [Tooltip("Seconds before despawning GameObject after death. Set to 0 to keep corpse.")]
    [SerializeField] private float destroyDelay = 3f;

    [Header("Effects")]
    [SerializeField] private GameObject hitEffectPrefab;

    // ── Audio & Visuals ──────────────────────────────────────────────────────
    [Header("Audio & Visuals")]
    [SerializeField] private Animator animator;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip alertClip;
    [SerializeField] private AudioClip attackClip;
    [SerializeField] private AudioClip hurtClip;
    [SerializeField] private AudioClip deathClip;
    [SerializeField] private AudioClip lootClip;
    [SerializeField] private string patrolSpeedParam = "Speed";
    [SerializeField] private string chaseBoolParam = "IsChasing";
    [SerializeField] private string attackTriggerParam = "Attack";
    [SerializeField] private string dieTriggerParam = "Die";

    // ── Events ───────────────────────────────────────────────────────────────
    [Header("Events")]
    public UnityEvent OnPlayerDetected;
    public UnityEvent OnPlayerLost;
    public UnityEvent OnAttack;
    public UnityEvent<float> OnAttackDealt;
    public UnityEvent<float> OnDamaged;
    public UnityEvent OnStealthTakedown;
    public UnityEvent OnLooted;
    public UnityEvent OnDeath;
    public UnityEvent<EnemyState> OnStateChanged;

    // ── Private Runtime State ─────────────────────────────────────────────────
    private EnemyState _currentState = EnemyState.Idle;
    private bool _isDead;
    private bool _isPlayerDetected;
    private bool _isLooted;
    private Vector3 _spawnPosition;
    private Vector3 _currentDestination;
    private Vector3 _lastKnownPosition;
    private bool _hasLastKnownPosition;

    private int _currentWaypointIndex;
    private int _waypointDirection = 1;
    private float _waitTimer;
    private float _searchTimer;
    private float _repathTimer;
    private float _nextAttackTime;

    // Search sweep state
    private readonly List<Vector3> _searchPoints = new List<Vector3>();
    private int   _searchPointIndex;
    private bool  _isScanning;
    private float _scanTimer;
    private float _alertTimer;
    private float _nextRangedShotTime;

    // Weapon runtime state
    private GameObject     _spawnedWeapon;
    private Transform      _activeMuzzleTransform;
    private ParticleSystem _activeMuzzleFlash;
    private AudioClip      _activeFireClip;
    private AudioClip      _activeReloadClip;
    private Vector3        _defaultWeaponLocalPos;
    private Quaternion     _defaultWeaponLocalRot;
    private Vector3        _currentWeaponPosRecoil;
    private Vector3        _currentWeaponRotRecoil;
    private int            _currentAmmo;
    private bool           _isReloading;
    private float          _reloadTimer;

    private MeshRenderer _renderer;
    private Color _originalColor = Color.white;
    private float _flashTimer;

    private NavMeshAgent _navAgent;
    private CharacterController _characterController;
    private FPSController _playerController;

    // ── Public Properties ────────────────────────────────────────────────────
    public EnemyState CurrentState => _currentState;
    public bool IsPlayerDetected => _isPlayerDetected;
    public bool IsHostile => isHostile;
    public bool IsDead => _isDead;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public NavMeshAgent Agent => _navAgent;

    // ── Unity Lifecycle ──────────────────────────────────────────────────────
    private void Awake()
    {
        currentHealth = maxHealth;
        _spawnPosition = transform.position;
        _currentDestination = _spawnPosition;

        _renderer = GetComponentInChildren<MeshRenderer>();
        if (_renderer != null && _renderer.material != null)
        {
            _originalColor = _renderer.material.color;
        }

        // Initialize NavMeshAgent
        if (navAgent == null) navAgent = GetComponent<NavMeshAgent>();
        if (navAgent == null) navAgent = gameObject.AddComponent<NavMeshAgent>();
        _navAgent = navAgent;
        ConfigureNavMeshAgent();

        _characterController = GetComponent<CharacterController>();

        // Ensure any pre-existing Rigidbody is kinematic while alive so it doesn't fight NavMeshAgent
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
        }

        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        if (animator == null)
        {
            animator = GetComponentInChildren<Animator>();
        }

        if (sightMask.value == 0)
        {
            sightMask = ~LayerMask.GetMask("Ignore Raycast");
        }

        ResolvePlayer();
        InitializeWeapon();
    }

    private void Start()
    {
        if (autoSnapToNavMesh)
        {
            SnapToNavMesh();
        }

        if (isHostile)
        {
            SetState(startState);
            if (_currentState == EnemyState.Patrol || _currentState == EnemyState.Idle)
            {
                SelectNextDestination();
            }
        }
    }

    private void Update()
    {
        HandleHitFlash();

        if (_isDead) return;

        UpdateWeaponReload();
        ResolvePlayer();

        if (isHostile)
        {
            UpdateAI();
        }
    }

    private void LateUpdate()
    {
        if (_isDead) return;

        UpdateWeaponVisuals();
    }

    // ── NavMeshAgent Setup & Snapping ─────────────────────────────────────────
    private void ConfigureNavMeshAgent()
    {
        if (_navAgent == null) return;

        _navAgent.speed = patrolSpeed;
        _navAgent.angularSpeed = angularSpeed;
        _navAgent.acceleration = acceleration;
        _navAgent.radius = agentRadius;
        _navAgent.height = agentHeight;
        _navAgent.stoppingDistance = stoppingDistance;
        _navAgent.areaMask = agentAreaMask;
        _navAgent.autoBraking = true;
        _navAgent.autoRepath = true;
        _navAgent.updateRotation = true;
    }

    private void SnapToNavMesh()
    {
        if (_navAgent == null) return;

        if (!_navAgent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 4.0f, agentAreaMask))
            {
                _navAgent.Warp(hit.position);
            }
        }
    }

    // ── Target Resolution ────────────────────────────────────────────────────
    private void ResolvePlayer()
    {
        if (playerTarget != null && _playerController != null) return;

        if (playerTarget == null)
        {
            GameObject playerGo = GameObject.FindWithTag("Player");
            if (playerGo != null)
            {
                playerTarget = playerGo.transform;
            }
        }

        if (playerTarget != null && _playerController == null)
        {
            _playerController = playerTarget.GetComponent<FPSController>();
        }

        if (playerTarget == null)
        {
#if UNITY_2023_1_OR_NEWER
            _playerController = FindFirstObjectByType<FPSController>();
#else
            _playerController = FindObjectOfType<FPSController>();
#endif
            if (_playerController != null)
            {
                playerTarget = _playerController.transform;
            }
        }
    }

    // ── AI State Machine ─────────────────────────────────────────────────────
    private void UpdateAI()
    {
        bool seesPlayer = CanSeePlayer();

        if (seesPlayer && playerTarget != null)
        {
            _lastKnownPosition = playerTarget.position;
            _hasLastKnownPosition = true;
        }

        switch (_currentState)
        {
            case EnemyState.Idle:
                UpdateIdle(seesPlayer);
                break;
            case EnemyState.Patrol:
                UpdatePatrol(seesPlayer);
                break;
            case EnemyState.Chase:
                UpdateChase(seesPlayer);
                break;
            case EnemyState.Search:
                UpdateSearch(seesPlayer);
                break;
            case EnemyState.Alert:
                UpdateAlert(seesPlayer);
                break;
            case EnemyState.Attack:
                UpdateAttack(seesPlayer);
                break;
        }

        UpdateAnimator();
    }

    private void SetState(EnemyState newState)
    {
        if (_currentState == newState) return;

        EnemyState oldState = _currentState;
        _currentState = newState;

        // ── Detection flag management ────────────────────────────────────────
        if (newState == EnemyState.Chase && oldState != EnemyState.Chase && oldState != EnemyState.Attack)
        {
            _isPlayerDetected = true;
            PlaySound(alertClip);
            OnPlayerDetected?.Invoke();
        }
        else if (newState == EnemyState.Search || newState == EnemyState.Alert)
        {
            // Remain 'detected' during sweep and cooldown — NPC is still suspicious
            _isPlayerDetected = true;
        }
        else if (newState != EnemyState.Chase && newState != EnemyState.Attack)
        {
            _isPlayerDetected = false;
        }

        // ── Per-state entry setup ────────────────────────────────────────────
        switch (newState)
        {
            case EnemyState.Search:
                // Generate a spread of NavMesh search points around the last known position
                GenerateSearchPoints();
                _searchPointIndex = 0;
                _isScanning       = false;
                _scanTimer        = 0f;
                PlaySound(searchClip);
                break;

            case EnemyState.Alert:
                // Begin the suspicion-cooldown countdown
                _alertTimer = alertDuration;
                PlaySound(suspicionClearClip);
                break;

            case EnemyState.Patrol:
            case EnemyState.Idle:
                // If we were in Alert, officially lose the player now
                if (oldState == EnemyState.Alert || oldState == EnemyState.Search)
                {
                    _hasLastKnownPosition = false;
                    _isPlayerDetected     = false;
                    OnPlayerLost?.Invoke();
                }
                break;
        }

        OnStateChanged?.Invoke(newState);
    }

    /// <summary>
    /// Generates <see cref="searchPointCount"/> reachable NavMesh points spread around
    /// <see cref="_lastKnownPosition"/> within <see cref="searchRadius"/>.
    /// Falls back to raw random positions when NavMesh sampling fails.
    /// </summary>
    private void GenerateSearchPoints()
    {
        _searchPoints.Clear();

        Vector3 origin = _hasLastKnownPosition ? _lastKnownPosition : transform.position;

        for (int i = 0; i < searchPointCount; i++)
        {
            // Spread points evenly around the circle with random jitter so the sweep feels organic
            float   angle     = (360f / searchPointCount) * i + Random.Range(-30f, 30f);
            float   radius    = Random.Range(searchRadius * 0.4f, searchRadius);
            Vector3 offset    = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * radius;
            Vector3 candidate = origin + offset;

            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, searchRadius, agentAreaMask))
            {
                _searchPoints.Add(hit.position);
            }
            else
            {
                // Keep the raw point so the agent tries anyway (might still path there)
                _searchPoints.Add(candidate);
            }
        }
    }

    // ── State Updates ────────────────────────────────────────────────────────
    private void UpdateIdle(bool seesPlayer)
    {
        if (seesPlayer)
        {
            SetState(EnemyState.Chase);
            return;
        }

        StopNavMovement();

        if (patrolType == PatrolType.Stationary) return;

        _waitTimer -= Time.deltaTime;
        if (_waitTimer <= 0f)
        {
            SelectNextDestination();
            SetState(EnemyState.Patrol);
        }
    }

    private void UpdatePatrol(bool seesPlayer)
    {
        if (seesPlayer)
        {
            SetState(EnemyState.Chase);
            return;
        }

        if (patrolType == PatrolType.Stationary)
        {
            SetState(EnemyState.Idle);
            return;
        }

        MoveNavTowards(_currentDestination, patrolSpeed);

        if (HasReachedDestination())
        {
            StopNavMovement();
            _waitTimer = patrolWaitTime;
            SetState(EnemyState.Idle);
        }
    }

    private void UpdateChase(bool seesPlayer)
    {
        if (playerTarget == null)
        {
            SetState(EnemyState.Patrol);
            return;
        }

        if (seesPlayer)
        {
            float distToPlayer = Vector3.Distance(transform.position, playerTarget.position);

            // Ranged attack: stop chasing and switch to Attack state to shoot
            if (enableRangedAttack && distToPlayer <= rangedRange)
            {
                StopNavMovement();
                SetState(EnemyState.Attack);
                return;
            }

            if (distToPlayer <= attackRange)
            {
                StopNavMovement();
                SetState(EnemyState.Attack);
                return;
            }

            // Update NavMesh path at throttled intervals to optimize performance
            _repathTimer -= Time.deltaTime;
            if (_repathTimer <= 0f)
            {
                _repathTimer = pathUpdateInterval;
                MoveNavTowards(playerTarget.position, chaseSpeed);
            }
        }
        else
        {
            // Player broke line of sight — switch to searching last known position
            _searchTimer = searchDuration;
            SetState(EnemyState.Search);
        }
    }

    private void UpdateSearch(bool seesPlayer)
    {
        // Re-acquire player immediately if spotted during sweep
        if (seesPlayer)
        {
            SetState(EnemyState.Chase);
            return;
        }

        // No search points generated yet (edge case) — fall through to Alert
        if (_searchPoints.Count == 0)
        {
            SetState(EnemyState.Alert);
            return;
        }

        // ── All points visited → enter Alert cooldown ────────────────────────
        if (_searchPointIndex >= _searchPoints.Count)
        {
            SetState(EnemyState.Alert);
            return;
        }

        Vector3 targetPoint = _searchPoints[_searchPointIndex];

        if (!_isScanning)
        {
            // ── Travel phase: move to the current search point ───────────────
            MoveNavTowards(targetPoint, searchSpeed);

            if (HasReachedSearchPoint(targetPoint))
            {
                // Arrived — begin scanning spin
                StopNavMovement();
                _isScanning = true;
                _scanTimer  = scanTimeAtPoint;
            }
        }
        else
        {
            // ── Scan phase: spin in place and check for player ───────────────
            // Disable NavMesh rotation so manual rotation takes over cleanly
            if (_navAgent != null && _navAgent.isActiveAndEnabled)
                _navAgent.updateRotation = false;

            transform.Rotate(Vector3.up, scanRotateSpeed * Time.deltaTime, Space.World);

            _scanTimer -= Time.deltaTime;
            if (_scanTimer <= 0f)
            {
                // Re-enable NavMesh rotation before moving to the next point
                if (_navAgent != null && _navAgent.isActiveAndEnabled)
                    _navAgent.updateRotation = true;

                _isScanning = false;
                _searchPointIndex++;
            }
        }
    }

    /// <summary>
    /// Arrival check for search points — uses a slightly tighter tolerance
    /// than <see cref="HasReachedDestination"/> so the agent actually stops at the spot.
    /// </summary>
    private bool HasReachedSearchPoint(Vector3 point)
    {
        if (_navAgent != null && _navAgent.isActiveAndEnabled && _navAgent.isOnNavMesh)
        {
            if (!_navAgent.pathPending && _navAgent.remainingDistance <= _navAgent.stoppingDistance + 0.3f)
            {
                return true;
            }
            return false;
        }
        return Vector3.Distance(transform.position, point) <= stoppingDistance + 0.3f;
    }

    private void UpdateAlert(bool seesPlayer)
    {
        // If player spotted during the cooldown window, resume chase immediately
        if (seesPlayer)
        {
            SetState(EnemyState.Chase);
            return;
        }

        // NPC stands still (or could slowly return toward spawn — kept subtle here)
        StopNavMovement();

        _alertTimer -= Time.deltaTime;
        if (_alertTimer <= 0f)
        {
            // Suspicion fully dissipated — resume patrol/idle
            SetState(patrolType == PatrolType.Stationary ? EnemyState.Idle : EnemyState.Patrol);

            if (_currentState == EnemyState.Patrol)
            {
                SelectNextDestination();
            }
        }
    }

    private void UpdateAttack(bool seesPlayer)
    {
        if (playerTarget == null)
        {
            SetState(EnemyState.Patrol);
            return;
        }

        StopNavMovement();

        // Rotate smoothly towards player during combat
        RotateTowards(playerTarget.position);

        float distToPlayer = Vector3.Distance(transform.position, playerTarget.position);

        // Lost sight — go back to chase to re-acquire
        if (!seesPlayer)
        {
            SetState(EnemyState.Chase);
            return;
        }

        // ── Melee: close range ────────────────────────────────────────────────
        if (distToPlayer <= attackRange)
        {
            if (Time.time >= _nextAttackTime)
            {
                _nextAttackTime = Time.time + attackRate;
                ExecuteAttack();
            }
            return;
        }

        // ── Ranged gun: stop and shoot from current position ─────────────────
        if (enableRangedAttack && distToPlayer <= rangedRange)
        {
            if (!_isReloading && Time.time >= _nextRangedShotTime)
            {
                _nextRangedShotTime = Time.time + rangedFireRate;
                ExecuteRangedAttack();
            }
            return;
        }

        // Out of both melee and ranged range — resume chasing
        SetState(EnemyState.Chase);
    }

    // ── Combat & Attack Mechanic ─────────────────────────────────────────────
    private void ExecuteAttack()
    {
        PlaySound(attackClip);

        if (animator != null && !string.IsNullOrEmpty(attackTriggerParam))
        {
            animator.SetTrigger(attackTriggerParam);
        }

        if (attackEffectPrefab != null)
        {
            Vector3 spawnPos = transform.position + transform.forward * 0.8f + Vector3.up * 1.2f;
            GameObject fx = Instantiate(attackEffectPrefab, spawnPos, transform.rotation);
            Destroy(fx, 1.5f);
        }

        if (playerTarget != null)
        {
            IDamageable playerDamageable = playerTarget.GetComponentInParent<IDamageable>();
            if (playerDamageable != null)
            {
                Vector3 hitPoint = playerTarget.position + targetOffset;
                Vector3 hitNormal = (playerTarget.position - transform.position).normalized;
                playerDamageable.TakeDamage(attackDamage, hitPoint, hitNormal);
            }
        }

        OnAttack?.Invoke();
        OnAttackDealt?.Invoke(attackDamage);
    }

    /// <summary>
    /// Fires the ranged projectile gun at the player using full weapon mechanics (muzzle, flash, recoil kick, ammo).
    /// Spawns a physical projectile from the weapon muzzle toward the player's torso.
    /// </summary>
    private void ExecuteRangedAttack()
    {
        if (playerTarget == null) return;

        if (_isReloading) return;

        if (_currentAmmo <= 0)
        {
            StartReload();
            return;
        }

        _currentAmmo--;

        AudioClip clipToPlay = _activeFireClip != null ? _activeFireClip : (gunshotClip != null ? gunshotClip : attackClip);
        PlaySound(clipToPlay);

        // Muzzle flash particle effect on the weapon
        if (_activeMuzzleFlash != null)
        {
            _activeMuzzleFlash.Play();
        }

        // Procedural weapon recoil kick (same mechanic as player weapon)
        if (enableWeaponKick && _spawnedWeapon != null)
        {
            _currentWeaponPosRecoil = new Vector3(
                Random.Range(-0.004f, 0.004f),
                kickUpY,
                -kickBackZ
            );
            _currentWeaponRotRecoil = new Vector3(
                -kickRotX,
                Random.Range(-1.2f, 1.2f),
                0f
            );
        }

        if (animator != null && !string.IsNullOrEmpty(attackTriggerParam))
        {
            animator.SetTrigger(attackTriggerParam);
        }

        // Precise spawn position: tip of the weapon's barrel (MuzzlePoint)
        Vector3 spawnPos = _activeMuzzleTransform != null
            ? _activeMuzzleTransform.position
            : transform.TransformPoint(muzzleOffset);

        Vector3 targetPos = playerTarget.position + targetOffset;
        Vector3 dir       = targetPos - spawnPos;

        if (dir.sqrMagnitude < 0.001f) dir = transform.forward;
        dir.Normalize();

        FPSProjectile.Spawn(
            transform,
            spawnPos,
            dir,
            rangedDamage,
            projectileSpeed,
            projectileLifetime,
            projectilePrefab,
            projectileImpactPrefab
        );

        OnAttack?.Invoke();
        OnAttackDealt?.Invoke(rangedDamage);

        if (_currentAmmo <= 0)
        {
            StartReload();
        }
    }

    private void StartReload()
    {
        if (_isReloading) return;
        _isReloading = true;
        _reloadTimer = reloadTime;

        AudioClip clip = _activeReloadClip != null ? _activeReloadClip : reloadClip;
        if (clip != null) PlaySound(clip);
    }

    // ── Weapon Helper Methods ────────────────────────────────────────────────
    private void InitializeWeapon()
    {
        _currentAmmo = magazineSize;

        if (weaponHolder == null)
        {
            Transform existingHolder = transform.Find("WeaponHolder");
            if (existingHolder != null)
            {
                weaponHolder = existingHolder;
            }
            else
            {
                GameObject holderGo = new GameObject("WeaponHolder");
                holderGo.transform.SetParent(transform, false);
                holderGo.transform.localPosition = weaponHolderOffset;
                holderGo.transform.localRotation = Quaternion.identity;
                weaponHolder = holderGo.transform;
            }
        }

        if (weaponPrefab == null)
        {
#if UNITY_EDITOR
            weaponPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FPS/Prefabs/Pistol.prefab");
            if (weaponPrefab == null)
                weaponPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Weapon.prefab");
#endif
        }

        if (weaponPrefab != null && weaponHolder != null)
        {
            _spawnedWeapon = Instantiate(weaponPrefab, weaponHolder);
            _spawnedWeapon.transform.localPosition = Vector3.zero;
            _spawnedWeapon.transform.localRotation = Quaternion.identity;

            _defaultWeaponLocalPos = _spawnedWeapon.transform.localPosition;
            _defaultWeaponLocalRot = _spawnedWeapon.transform.localRotation;

            FPSWeapon fpsWeapon = _spawnedWeapon.GetComponent<FPSWeapon>();
            if (fpsWeapon != null)
            {
                fpsWeapon.enabled = false;
                _activeMuzzleTransform = fpsWeapon.MuzzlePoint;
                _activeMuzzleFlash     = fpsWeapon.MuzzleFlashFX;
                if (fpsWeapon.FireClip != null)   _activeFireClip   = fpsWeapon.FireClip;
                if (fpsWeapon.ReloadClip != null) _activeReloadClip = fpsWeapon.ReloadClip;
            }

            if (_activeMuzzleTransform == null)
            {
                Transform mp = _spawnedWeapon.transform.Find("MuzzlePoint");
                if (mp != null) _activeMuzzleTransform = mp;
            }

            if (_activeMuzzleFlash == null)
            {
                _activeMuzzleFlash = _spawnedWeapon.GetComponentInChildren<ParticleSystem>();
            }
        }
    }

    private void UpdateWeaponReload()
    {
        if (!_isReloading) return;

        _reloadTimer -= Time.deltaTime;
        if (_reloadTimer <= 0f)
        {
            _isReloading = false;
            _currentAmmo = magazineSize;
        }
    }

    private void UpdateWeaponVisuals()
    {
        // Procedural weapon recoil return
        if (enableWeaponKick && _spawnedWeapon != null)
        {
            _currentWeaponPosRecoil = Vector3.Lerp(_currentWeaponPosRecoil, Vector3.zero, weaponRecoilReturn * Time.deltaTime);
            _currentWeaponRotRecoil = Vector3.Lerp(_currentWeaponRotRecoil, Vector3.zero, weaponRecoilReturn * Time.deltaTime);

            _spawnedWeapon.transform.localPosition = _defaultWeaponLocalPos + _currentWeaponPosRecoil;
            _spawnedWeapon.transform.localRotation = _defaultWeaponLocalRot * Quaternion.Euler(_currentWeaponRotRecoil);
        }

        // Aim weapon holder smoothly at player when in combat
        if (weaponHolder != null && playerTarget != null && (_currentState == EnemyState.Attack || _currentState == EnemyState.Chase))
        {
            Vector3 aimTarget = playerTarget.position + targetOffset;
            Vector3 aimDir    = (aimTarget - weaponHolder.position).normalized;
            if (aimDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(aimDir);
                weaponHolder.rotation = Quaternion.Slerp(weaponHolder.rotation, targetRot, manualRotationSpeed * 1.5f * Time.deltaTime);
            }
        }
        else if (weaponHolder != null)
        {
            weaponHolder.localRotation = Quaternion.Slerp(weaponHolder.localRotation, Quaternion.identity, manualRotationSpeed * Time.deltaTime);
        }
    }

    // ── Detection (Raycast & Distance Check) ──────────────────────────────────
    /// <summary>
    /// Checks whether the player is currently detected via distance, field of view, and raycast line-of-sight.
    /// </summary>
    public bool CanSeePlayer()
    {
        if (playerTarget == null) return false;

        Vector3 eyePos    = transform.position + eyeOffset;
        Vector3 targetPos = playerTarget.position + targetOffset;
        float   distance  = Vector3.Distance(eyePos, targetPos);

        // During Alert the NPC is hyper-aware — expand both detection ranges
        float alertMult = (_currentState == EnemyState.Alert) ? alertDetectionMultiplier : 1f;

        // 1. Distance check
        if (distance > detectionRadius * alertMult) return false;

        // 2. Close proximity / hearing check (360 degrees)
        float effectiveProximity = closeDetectRadius * alertMult;
        if (_playerController != null)
        {
            if (_playerController.IsCrouching) effectiveProximity *= crouchDetectionMultiplier;
            else if (_playerController.IsSprinting) effectiveProximity *= sprintDetectionMultiplier;
        }

        if (distance <= effectiveProximity)
        {
            if (!Physics.Linecast(eyePos, targetPos, sightMask, QueryTriggerInteraction.Ignore))
            {
                return true;
            }
        }

        // 3. Field of View angle check
        Vector3 dirToTarget = (targetPos - eyePos).normalized;
        float   angle       = Vector3.Angle(transform.forward, dirToTarget);
        if (angle > fieldOfViewAngle * 0.5f) return false;

        // 4. Raycast Line of Sight check
        Vector3 rayStart    = eyePos + transform.forward * 0.25f;
        float   rayDistance = Vector3.Distance(rayStart, targetPos);

        if (Physics.Raycast(rayStart, (targetPos - rayStart).normalized, out RaycastHit hit, rayDistance + 0.5f, sightMask, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == playerTarget || hit.transform.IsChildOf(playerTarget))
            {
                return true;
            }
            return false;
        }

        return true;
    }

    // ── NavMeshAgent Movement Control ────────────────────────────────────────
    /// <summary>
    /// Directs the NavMeshAgent toward the target destination at the specified speed.
    /// Falls back to direct movement if NavMesh is unbaked or agent is disabled.
    /// </summary>
    private void MoveNavTowards(Vector3 destination, float speed)
    {
        if (_navAgent != null && _navAgent.isActiveAndEnabled && _navAgent.isOnNavMesh)
        {
            _navAgent.isStopped = false;
            _navAgent.updateRotation = true;
            _navAgent.speed = speed;
            _navAgent.stoppingDistance = stoppingDistance;

            // Only refresh path if destination has shifted or path is lost
            if ((_navAgent.destination - destination).sqrMagnitude > 0.04f || !_navAgent.hasPath)
            {
                _navAgent.SetDestination(destination);
            }
            return;
        }

        // Direct movement fallback
        Vector3 direction = (destination - transform.position);
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.05f)
        {
            RotateTowards(destination);

            if (direction.magnitude > stoppingDistance)
            {
                if (_characterController != null && _characterController.enabled)
                {
                    Vector3 move = direction.normalized * speed + Vector3.down * 9.81f;
                    _characterController.Move(move * Time.deltaTime);
                }
                else
                {
                    Vector3 dest = new Vector3(destination.x, transform.position.y, destination.z);
                    transform.position = Vector3.MoveTowards(transform.position, dest, speed * Time.deltaTime);
                }
            }
        }
    }

    /// <summary>
    /// Halts NavMeshAgent movement and clears the active path.
    /// </summary>
    private void StopNavMovement()
    {
        if (_navAgent != null && _navAgent.isActiveAndEnabled && _navAgent.isOnNavMesh)
        {
            _navAgent.isStopped = true;
            _navAgent.velocity = Vector3.zero;
            if (_navAgent.hasPath)
            {
                _navAgent.ResetPath();
            }
        }
    }

    /// <summary>
    /// Verifies if the NavMeshAgent has completed its path and reached the destination.
    /// </summary>
    private bool HasReachedDestination()
    {
        if (_navAgent != null && _navAgent.isActiveAndEnabled && _navAgent.isOnNavMesh)
        {
            if (!_navAgent.pathPending)
            {
                if (_navAgent.remainingDistance <= _navAgent.stoppingDistance)
                {
                    if (!_navAgent.hasPath || _navAgent.velocity.sqrMagnitude < 0.1f)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        return Vector3.Distance(transform.position, _currentDestination) <= waypointTolerance;
    }

    private void RotateTowards(Vector3 targetPos)
    {
        Vector3 lookDir = (targetPos - transform.position);
        lookDir.y = 0f;
        if (lookDir.sqrMagnitude > 0.001f)
        {
            Quaternion targetRotation = Quaternion.LookRotation(lookDir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, manualRotationSpeed * Time.deltaTime);
        }
    }

    // ── Patrol Destination Selection ─────────────────────────────────────────
    private void SelectNextDestination()
    {
        if (patrolType == PatrolType.Waypoints && waypoints != null && waypoints.Length > 0)
        {
            switch (waypointLoopType)
            {
                case WaypointLoopType.Loop:
                    _currentWaypointIndex = (_currentWaypointIndex + 1) % waypoints.Length;
                    break;
                case WaypointLoopType.PingPong:
                    _currentWaypointIndex += _waypointDirection;
                    if (_currentWaypointIndex >= waypoints.Length)
                    {
                        _currentWaypointIndex = Mathf.Max(0, waypoints.Length - 2);
                        _waypointDirection = -1;
                    }
                    else if (_currentWaypointIndex < 0)
                    {
                        _currentWaypointIndex = Mathf.Min(1, waypoints.Length - 1);
                        _waypointDirection = 1;
                    }
                    break;
                case WaypointLoopType.Random:
                    if (waypoints.Length > 1)
                    {
                        int next;
                        do { next = Random.Range(0, waypoints.Length); }
                        while (next == _currentWaypointIndex);
                        _currentWaypointIndex = next;
                    }
                    break;
            }

            if (waypoints[_currentWaypointIndex] != null)
            {
                _currentDestination = waypoints[_currentWaypointIndex].position;
                return;
            }
        }

        if (patrolType == PatrolType.Wander)
        {
            Vector2 circle = Random.insideUnitCircle * wanderRadius;
            Vector3 randomPoint = _spawnPosition + new Vector3(circle.x, 0f, circle.y);

            if (NavMesh.SamplePosition(randomPoint, out NavMeshHit hit, wanderRadius, agentAreaMask))
            {
                _currentDestination = hit.position;
            }
            else
            {
                _currentDestination = randomPoint;
            }
            return;
        }

        _currentDestination = _spawnPosition;
    }

    // ── Animator ─────────────────────────────────────────────────────────────
    private void UpdateAnimator()
    {
        if (animator == null) return;

        float speed = 0f;
        if (_navAgent != null && _navAgent.isActiveAndEnabled && _navAgent.isOnNavMesh)
        {
            speed = _navAgent.velocity.magnitude;
        }
        else
        {
            if      (_currentState == EnemyState.Patrol) speed = patrolSpeed;
            else if (_currentState == EnemyState.Chase)  speed = chaseSpeed;
            else if (_currentState == EnemyState.Search) speed = searchSpeed;
            // Alert and Idle are stationary — speed stays 0
        }

        if (!string.IsNullOrEmpty(patrolSpeedParam))
            animator.SetFloat(patrolSpeedParam, speed);

        if (!string.IsNullOrEmpty(chaseBoolParam))
            animator.SetBool(chaseBoolParam, _currentState == EnemyState.Chase);
    }

    // ── IDamageable ──────────────────────────────────────────────────────────
    public void TakeDamage(float damage, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (_isDead) return;

        currentHealth -= damage;
        Debug.Log($"[{name}] took {damage} damage. HP: {currentHealth}/{maxHealth}");

        // Hit marker feedback
        FPSHUD.Instance?.ShowHitMarker();

        // Hit flash
        if (_renderer != null)
        {
            _renderer.material.color = Color.white;
            _flashTimer = 0.08f;
        }

        // Spawn hit particles
        SpawnHitEffect(hitPoint, hitNormal);

        PlaySound(hurtClip);
        OnDamaged?.Invoke(damage);

        // Alert hostile NPC to player when damaged
        if (isHostile && _currentState != EnemyState.Dead)
        {
            if (playerTarget != null)
            {
                _lastKnownPosition = playerTarget.position;
                _hasLastKnownPosition = true;
            }
            SetState(EnemyState.Chase);
        }

        if (currentHealth <= 0f)
            Die();
    }

    // ── Death ────────────────────────────────────────────────────────────────
    private void Die()
    {
        if (_isDead) return;
        _isDead = true;
        SetState(EnemyState.Dead);
        Debug.Log($"[{name}] died.");

        PlaySound(deathClip);
        OnDeath?.Invoke();

        if (animator != null && !string.IsNullOrEmpty(dieTriggerParam))
        {
            animator.SetTrigger(dieTriggerParam);
        }

        // Disable AI NavMesh navigation
        if (_navAgent != null)
        {
            _navAgent.isStopped = true;
            _navAgent.ResetPath();
            _navAgent.enabled = false;
        }

        if (_characterController != null)
        {
            _characterController.enabled = false;
        }

        if (_renderer != null)
            _renderer.material.color = new Color(0.25f, 0.25f, 0.25f);

        // Physics reaction to topple over
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.AddForce(Vector3.up * 1.5f + Random.insideUnitSphere * 2f, ForceMode.Impulse);
        rb.AddTorque(Random.insideUnitSphere * 15f, ForceMode.Impulse);

        if (allowLooting)
        {
            // Keep collider enabled so player can aim and press [E] to loot corpse
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = true;

            if (destroyDelay > 0f)
            {
                Destroy(gameObject, Mathf.Max(destroyDelay, 30f));
            }
        }
        else
        {
            Collider col = GetComponent<Collider>();
            if (col != null) col.enabled = false;

            if (destroyDelay > 0f)
            {
                Destroy(gameObject, destroyDelay);
            }
        }
    }

    // ── Hit Effect & Flash ───────────────────────────────────────────────────
    private void SpawnHitEffect(Vector3 point, Vector3 normal)
    {
        if (hitEffectPrefab != null)
        {
            GameObject fx = Instantiate(hitEffectPrefab, point, Quaternion.LookRotation(normal));
            Destroy(fx, 2f);
        }
    }

    private void HandleHitFlash()
    {
        if (_flashTimer > 0f)
        {
            _flashTimer -= Time.deltaTime;
            if (_flashTimer <= 0f && _renderer != null && !_isDead)
            {
                _renderer.material.color = _originalColor;
            }
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip == null) return;
        if (audioSource != null)
        {
            audioSource.PlayOneShot(clip);
        }
        else
        {
            AudioSource.PlayClipAtPoint(clip, transform.position);
        }
    }

    // ── IInteractable ────────────────────────────────────────────────────────
    public string InteractLabel
    {
        get
        {
            if (_isDead)
            {
                if (!allowLooting) return string.Empty;
                return _isLooted ? "Corpse (Searched)" : $"Search Corpse (+{lootAmmoAmount} Ammo)";
            }

            if (allowStealthTakedown && CanPerformStealthTakedown(null))
            {
                return "Stealth Takedown";
            }

            return string.Empty;
        }
    }

    public bool CanInteract(FPSInteractor interactor)
    {
        if (_isDead)
        {
            return allowLooting && !_isLooted;
        }

        if (allowStealthTakedown)
        {
            return CanPerformStealthTakedown(interactor);
        }

        return false;
    }

    public void Interact(FPSInteractor interactor)
    {
        if (_isDead)
        {
            if (allowLooting && !_isLooted)
            {
                LootCorpse(interactor);
            }
            return;
        }

        if (allowStealthTakedown && CanPerformStealthTakedown(interactor))
        {
            PerformStealthTakedown(interactor);
        }
    }

    private bool CanPerformStealthTakedown(FPSInteractor interactor)
    {
        if (_isDead || !allowStealthTakedown) return false;

        if (_currentState == EnemyState.Chase || _currentState == EnemyState.Attack)
            return false;

        Vector3 playerPos;
        if (interactor != null)
            playerPos = interactor.transform.position;
        else if (playerTarget != null)
            playerPos = playerTarget.position;
        else
            return false;

        float dist = Vector3.Distance(transform.position, playerPos);
        if (dist > stealthTakedownRange) return false;

        Vector3 toPlayer = (playerPos - transform.position).normalized;
        toPlayer.y = 0f;
        float dot = Vector3.Dot(transform.forward, toPlayer);

        return dot < -0.2f;
    }

    private void PerformStealthTakedown(FPSInteractor interactor)
    {
        Debug.Log($"[{name}] was eliminated via Stealth Takedown!");
        OnStealthTakedown?.Invoke();
        TakeDamage(currentHealth + 10f, transform.position + Vector3.up, Vector3.up);
    }

    private void LootCorpse(FPSInteractor interactor)
    {
        _isLooted = true;
        Debug.Log($"[{name}] corpse looted.");

        if (lootAmmoAmount > 0)
        {
            FPSWeaponManager wm = interactor != null ? interactor.GetComponent<FPSWeaponManager>() : null;
            if (wm == null && playerTarget != null)
                wm = playerTarget.GetComponent<FPSWeaponManager>();

            if (wm != null && wm.CurrentWeapon != null)
            {
                wm.CurrentWeapon.AddAmmo(lootAmmoAmount);
                Debug.Log($"[FPSEnemy] Looted {lootAmmoAmount} ammo into {wm.CurrentWeapon.WeaponName}.");
            }
        }

        if (!string.IsNullOrEmpty(lootItemId) && FPSInventory.Instance != null)
        {
            FPSInventory.Instance.AddItem(lootItemId, lootItemDisplayName, lootItemIcon, lootItemQuantity);
            Debug.Log($"[FPSEnemy] Looted {lootItemDisplayName} into inventory.");
        }

        PlaySound(lootClip);
        OnLooted?.Invoke();
    }

    // ── Gizmos & Scene Debugging ─────────────────────────────────────────────
#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        Vector3 eyePos = transform.position + eyeOffset;

        // 1. Sight range sphere
        Gizmos.color = new Color(1f, 0.92f, 0.016f, 0.35f);
        Gizmos.DrawWireSphere(eyePos, detectionRadius);

        // 2. Field of View cone
        Vector3 leftDir = Quaternion.Euler(0f, -fieldOfViewAngle * 0.5f, 0f) * transform.forward;
        Vector3 rightDir = Quaternion.Euler(0f, fieldOfViewAngle * 0.5f, 0f) * transform.forward;
        Gizmos.color = Color.yellow;
        Gizmos.DrawRay(eyePos, leftDir * detectionRadius);
        Gizmos.DrawRay(eyePos, rightDir * detectionRadius);

        // 3. Proximity / Hearing sphere
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
        Gizmos.DrawWireSphere(transform.position, closeDetectRadius);

        // 4. Melee attack range sphere
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);

        // 4b. Ranged gun range sphere
        if (enableRangedAttack)
        {
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, rangedRange);
        }

        // 5. Patrol Wander Radius
        if (patrolType == PatrolType.Wander)
        {
            Vector3 center = Application.isPlaying ? _spawnPosition : transform.position;
            Gizmos.color = new Color(0.2f, 0.6f, 1f, 0.4f);
            Gizmos.DrawWireSphere(center, wanderRadius);
        }

        // 6. Waypoints Path
        if (patrolType == PatrolType.Waypoints && waypoints != null && waypoints.Length > 0)
        {
            Gizmos.color = Color.cyan;
            for (int i = 0; i < waypoints.Length; i++)
            {
                if (waypoints[i] == null) continue;
                Gizmos.DrawSphere(waypoints[i].position, 0.3f);

                int next = (i + 1) % waypoints.Length;
                if (waypoints[next] != null)
                {
                    Gizmos.DrawLine(waypoints[i].position, waypoints[next].position);
                }
            }
        }

        // 7. Runtime Target / Last Known Pos Lines
        if (Application.isPlaying)
        {
            if (_currentState == EnemyState.Chase && playerTarget != null)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawLine(eyePos, playerTarget.position + targetOffset);
            }
            else if (_currentState == EnemyState.Search && _hasLastKnownPosition)
            {
                // Last known position marker
                Gizmos.color = Color.magenta;
                Gizmos.DrawLine(eyePos, _lastKnownPosition);
                Gizmos.DrawWireCube(_lastKnownPosition, Vector3.one * 0.5f);

                // Draw all generated search points
                for (int i = 0; i < _searchPoints.Count; i++)
                {
                    bool isCurrent = (i == _searchPointIndex);
                    bool isVisited = (i < _searchPointIndex);

                    // Current target: bright cyan; visited: grey; upcoming: white
                    Gizmos.color = isCurrent ? Color.cyan : (isVisited ? Color.grey : Color.white);
                    Gizmos.DrawSphere(_searchPoints[i], isCurrent ? 0.35f : 0.2f);

                    // Line from NPC to current search target
                    if (isCurrent)
                    {
                        Gizmos.color = new Color(0f, 1f, 1f, 0.7f);
                        Gizmos.DrawLine(transform.position + Vector3.up * 0.5f, _searchPoints[i]);
                    }

                    // Connect points in order
                    if (i < _searchPoints.Count - 1)
                    {
                        Gizmos.color = new Color(1f, 1f, 1f, 0.25f);
                        Gizmos.DrawLine(_searchPoints[i], _searchPoints[i + 1]);
                    }
                }

                // Search radius indicator around last known pos
                Gizmos.color = new Color(1f, 0f, 1f, 0.15f);
                Gizmos.DrawWireSphere(_lastKnownPosition, searchRadius);
            }
            else if (_currentState == EnemyState.Alert)
            {
                // Pulsing orange alert radius — uses alertDetectionMultiplier to show expanded awareness
                Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
                Gizmos.DrawWireSphere(eyePos, detectionRadius * alertDetectionMultiplier);

                // Last known position marker (NPC still remembers where the player was)
                if (_hasLastKnownPosition)
                {
                    Gizmos.color = new Color(1f, 0.5f, 0f, 0.8f);
                    Gizmos.DrawWireCube(_lastKnownPosition, Vector3.one * 0.4f);
                    Gizmos.DrawLine(eyePos, _lastKnownPosition);
                }
            }

            // 8. NavMesh Agent Path Visualization
            if (_navAgent != null && _navAgent.hasPath)
            {
                Gizmos.color = Color.green;
                Vector3[] corners = _navAgent.path.corners;
                for (int i = 0; i < corners.Length - 1; i++)
                {
                    Gizmos.DrawLine(corners[i] + Vector3.up * 0.1f, corners[i + 1] + Vector3.up * 0.1f);
                }
            }

            // 9. State label — colour-coded by state
            Color labelColor = _currentState switch
            {
                EnemyState.Chase  or EnemyState.Attack => Color.red,
                EnemyState.Search                      => Color.magenta,
                EnemyState.Alert                       => new Color(1f, 0.5f, 0f), // orange
                _                                      => Color.white
            };

            string labelExtra = _currentState == EnemyState.Alert
                ? $" ({_alertTimer:F1}s)"
                : _currentState == EnemyState.Search
                    ? $" ({_searchPointIndex}/{_searchPoints.Count})"
                    : string.Empty;

            GUIStyle style = new GUIStyle();
            style.normal.textColor = labelColor;
            style.fontSize         = 12;
            style.fontStyle        = FontStyle.Bold;
            Handles.Label(transform.position + Vector3.up * 2.3f, $"[{name}] {_currentState}{labelExtra}", style);
        }
    }
#endif
}
