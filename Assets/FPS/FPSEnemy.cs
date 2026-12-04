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
    TakeCover,  // Moving to or holding behind cover while reloading/recovering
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
    [SerializeField] private float detectionRadius = 30f;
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
    [SerializeField] private float projectileSpeed = 60f;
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
    [SerializeField] private AudioClip[] gunshotVariants;
    [SerializeField] private AudioClip[] shotTailClips;
    [SerializeField, Range(0f, 1f)] private float shotTailVolume = 0.55f;
    [SerializeField, Min(0f)] private float shotTailDelay = 0.12f;

    // ── Weapon Holding & Mechanics ───────────────────────────────────────────
    [Header("Enemy Weapon (Same as Player)")]
    [Tooltip("Optional reusable gun profile. When assigned, it configures the weapon prefab, combat stats, ammo and firing audio below.")]
    [SerializeField] private EnemyGunProfile gunProfile;
    [Tooltip("Optional one-stop profile that selects the gun, summon item, and behavior tuning.")]
    [SerializeField] private NPCLoadoutProfile npcLoadoutProfile;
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
    [Tooltip("Damping applied to this enemy's independent recoil spring.")]
    [SerializeField] private float weaponRecoilReturn = 20f;
    [SerializeField, Min(0.01f)] private float maxWeaponKickDistance = 0.16f;
    [SerializeField, Min(1f)] private float maxWeaponKickRotation = 16f;
    [SerializeField, Min(1f)] private float weaponRecoilSpring = 280f;
    [Tooltip("Strength of the immediate kick added for each shot.")]
    [SerializeField, Min(0.1f)] private float weaponRecoilImpulse = 14f;

    [Header("Weapon Hand Attachment Offset")]
    [Tooltip("Attach WeaponHolder to the humanoid RightHand bone when available.")]
    [SerializeField] private bool attachWeaponToRightHand = true;
    [Tooltip("Local position offset of the weapon relative to the RightHand bone.")]
    [SerializeField] private Vector3 weaponHandOffset = new Vector3(0.02f, 0.08f, 0.02f);
    [Tooltip("Local Euler rotation of the weapon relative to the RightHand bone.")]
    [SerializeField] private Vector3 weaponHandEuler = new Vector3(0f, 90f, -90f);
    [Tooltip("Local scale of the attached weapon holder.")]
    [SerializeField] private Vector3 weaponHandScale = Vector3.one;

    [Header("Weapon Magazine & Reload")]
    [Tooltip("Number of shots before the enemy must reload.")]
    [SerializeField] private int magazineSize = 12;
    [Tooltip("Seconds required to reload.")]
    [SerializeField] private float reloadTime = 2.0f;
    [SerializeField, Min(0)] private int maxReserveAmmo = 180;
    [Tooltip("Sound played when enemy reloads.")]
    [SerializeField] private AudioClip reloadClip;
    [SerializeField] private AudioClip[] reloadSequenceClips;

    // ── Tactical Combat Movement ─────────────────────────────────────────────
    [Header("Tactical Combat Movement")]
    [Tooltip("Hold ground while actively shooting instead of constantly strafing.")]
    [SerializeField] private bool holdPositionWhileShooting = true;
    [Tooltip("Strafe and maintain spacing during ranged combat when holdPositionWhileShooting is false.")]
    [SerializeField] private bool enableCombatStrafe = false;
    [Tooltip("Ideal combat distance the enemy tries to maintain during ranged firefights.")]
    [SerializeField] private float preferredCombatDistance = 8.0f;
    [Tooltip("If player gets closer than this during ranged combat, enemy backs up.")]
    [SerializeField] private float minCombatDistance = 3.5f;
    [Tooltip("Speed while strafing or backing up in combat.")]
    [SerializeField] private float strafeSpeed = 2.5f;
    [Tooltip("Seconds between strafe direction changes.")]
    [SerializeField] private float strafeInterval = 2.5f;
    [Tooltip("Grace time in seconds before leaving Attack state when line of sight is briefly broken.")]
    [SerializeField] private float loseSightGraceTime = 1.5f;
    [Tooltip("Random angular spread (degrees) applied to enemy ranged shots.")]
    [SerializeField] private float rangedAimSpread = 2.5f;

    // ── Cover Mechanic ───────────────────────────────────────────────────────
    [Header("Cover Mechanic")]
    [Tooltip("Allow enemy to seek nearby cover when reloading or after firing a burst.")]
    [SerializeField] private bool enableCover = true;
    [Tooltip("Radius around the enemy to search for cover obstacles.")]
    [SerializeField] private float coverSearchRadius = 14f;
    [Tooltip("Layers considered solid cover obstacles.")]
    [SerializeField] private LayerMask coverMask = ~0;
    [Tooltip("Seconds to hold behind cover before peeking/re-engaging.")]
    [SerializeField] private float coverStayDuration = 2.2f;
    [Tooltip("Number of ranged shots fired before seeking cover (0 = only on reload).")]
    [SerializeField] private int shotsBeforeCover = 4;
    [Tooltip("Minimum seconds between cover transitions.")]
    [SerializeField] private float coverCooldown = 5.0f;

    // ── Inverse Kinematics (IK) ──────────────────────────────────────────────
    [Header("Inverse Kinematics (IK)")]
    [Tooltip("Enable the humanoid IK relay for look-at and optional weapon-hand IK.")]
    [SerializeField] private bool enableIK = true;
    [Tooltip("Enable hand IK for holding/aiming the weapon. Look-at IK remains controlled by Enable IK.")]
    [SerializeField] private bool enableWeaponHandIK = true;

    // ── Squad Awareness ──────────────────────────────────────────────────────
    [Header("Squad Awareness")]
    [Tooltip("Radius within which nearby allies are alerted when this NPC spots the player or takes damage.")]
    [SerializeField] private float alertAlliesRadius = 10f;
    [Tooltip("Minimum seconds between playing hit-reaction animations.")]
    [SerializeField] private float hitReactionCooldown = 0.8f;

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
    [Tooltip("Optional reusable item profile for a world pickup on death and rewards when searching the corpse.")]
    [SerializeField] private EnemySummonItemProfile summonItemProfile;

    // ── Health & Death ───────────────────────────────────────────────────────
    [Header("Health")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float currentHealth;

    [Header("Headshot")]
    [Tooltip("Damage multiplier when a weapon hits the head hitbox.")]
    [SerializeField, Min(1f)] private float headshotDamageMultiplier = 2f;
    [Tooltip("Radius of the trigger collider created on the humanoid head bone.")]
    [SerializeField, Min(0.05f)] private float headshotColliderRadius = 0.14f;

    [Header("Limb Damage Distribution")]
    [Tooltip("Torso damage multiplier. Lower than 1 reduces damage to the central body.")]
    [SerializeField, Min(0.05f)] private float torsoDamageMultiplier = 1f;
    [SerializeField, Min(0.05f)] private float armDamageMultiplier = 0.75f;
    [SerializeField, Min(0.05f)] private float legDamageMultiplier = 0.65f;
    [SerializeField, Min(0.04f)] private float torsoHitboxRadius = 0.24f;
    [SerializeField, Min(0.03f)] private float armHitboxRadius = 0.085f;
    [SerializeField, Min(0.03f)] private float legHitboxRadius = 0.11f;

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
    [SerializeField] private string moveXParam = "MoveX";
    [SerializeField] private string moveZParam = "MoveZ";
    [SerializeField] private string chaseBoolParam = "IsChasing";
    [SerializeField] private string reloadBoolParam = "IsReloading";
    [SerializeField] private string crouchBoolParam = "IsCrouching";
    [SerializeField] private string attackTriggerParam = "Attack";
    [SerializeField] private string hitTriggerParam = "Hit";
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
    private Vector3 _lastKnownAimPosition;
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
    private Vector3        _weaponRecoilPositionVelocity;
    private Vector3        _weaponRecoilRotationVelocity;
    private int            _currentAmmo;
    private int            _currentReserveAmmo;
    private bool           _isReloading;
    private float          _reloadTimer;

    private readonly List<Renderer> _bodyRenderers = new List<Renderer>();
    private readonly List<Color> _originalColors = new List<Color>();
    private float _flashTimer;
    private float _nextHitReactionTime;
    private float _loseSightTimer;
    private float _strafeTimer;
    private int   _strafeDir = 1;
    private Vector3 _prevPosition;
    private Vector3 _computedVelocity;

    private NavMeshAgent _navAgent;
    private CharacterController _characterController;
    private FPSController _playerController;
    private Burntwax.PlayerStateMachine _bwPlayerState;
    private EnemyIKRelay _ikRelay;
    private NPCEventHub _eventHub;
    private Transform _externalAimTarget;

    // Ragdoll state
    private readonly List<Rigidbody> _ragdollBodies = new List<Rigidbody>();
    private readonly List<Collider> _ragdollColliders = new List<Collider>();
    private Rigidbody _ragdollHipsRb;
    private Vector3 _lastHitImpulseDir;

    // Cover runtime state
    private Vector3 _coverPosition;
    private bool _hasReachedCover;
    private bool _usingPhysicalCover;
    private float _coverTimer;
    private float _nextCoverAllowedTime;
    private int _shotsFiredInBurst;

    // ── Public Properties ────────────────────────────────────────────────────
    public EnemyState CurrentState => _currentState;
    public bool IsPlayerDetected => _isPlayerDetected;
    public bool IsHostile => isHostile;
    public bool IsDead => _isDead;
    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public float HealthFraction => maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;
    public NavMeshAgent Agent => _navAgent;
    public float AlertAlliesRadius => alertAlliesRadius;

    /// <summary>Lets ally or scripted NPC behaviors drive weapon IK toward their own target.</summary>
    public void SetExternalAimTarget(Transform target) => _externalAimTarget = target;

    // ── Unity Lifecycle ──────────────────────────────────────────────────────
    private void Awake()
    {
        currentHealth = maxHealth;
        _spawnPosition = transform.position;
        _currentDestination = _spawnPosition;
        _prevPosition = transform.position;
        _strafeDir = Random.value > 0.5f ? 1 : -1;
        _strafeTimer = Random.Range(0.5f, strafeInterval);

        CacheBodyRenderers();

        _eventHub = GetComponent<NPCEventHub>();
        if (_eventHub == null) _eventHub = gameObject.AddComponent<NPCEventHub>();
        if (GetComponent<NPCSquadAlertBehavior>() == null) gameObject.AddComponent<NPCSquadAlertBehavior>();

        ApplyNPCLoadoutProfile();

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

        if (enableIK && animator != null && animator.isHuman)
        {
            _ikRelay = animator.GetComponent<EnemyIKRelay>();
            if (_ikRelay == null)
            {
                _ikRelay = animator.gameObject.AddComponent<EnemyIKRelay>();
            }
        }

        CacheRagdoll();
        CreateHeadshotHitbox();

        if (sightMask.value == 0)
        {
            sightMask = ~LayerMask.GetMask("Ignore Raycast");
        }

        ResolvePlayer();
        ApplyGunProfile();
        InitializeWeapon();
    }

    private void ApplyNPCLoadoutProfile()
    {
        if (npcLoadoutProfile == null) return;

        if (npcLoadoutProfile.gun != null) gunProfile = npcLoadoutProfile.gun;
        if (npcLoadoutProfile.summonItem != null) summonItemProfile = npcLoadoutProfile.summonItem;
        NPCBehaviorProfile behavior = npcLoadoutProfile.behavior;
        if (behavior == null) return;

        detectionRadius = behavior.detectionRadius;
        fieldOfViewAngle = behavior.fieldOfViewAngle;
        closeDetectRadius = behavior.closeDetectRadius;
        searchDuration = behavior.searchDuration;
        chaseSpeed = behavior.chaseSpeed;
        patrolSpeed = behavior.patrolSpeed;
        stoppingDistance = behavior.stoppingDistance;
        enableCover = behavior.enableCover;
        coverSearchRadius = behavior.coverSearchRadius;
        coverStayDuration = behavior.coverStayDuration;
        alertAlliesRadius = behavior.squadAlertRadius;
        shotsBeforeCover = behavior.shotsBeforeCover;
    }

    private void ApplyGunProfile()
    {
        if (gunProfile == null)
        {
            return;
        }

        if (gunProfile.weaponPrefab != null)
        {
            weaponPrefab = gunProfile.weaponPrefab;
        }

        rangedRange = gunProfile.rangedRange;
        rangedFireRate = gunProfile.fireInterval;
        rangedDamage = gunProfile.damage;
        rangedAimSpread = Mathf.Atan(gunProfile.baseSpread) * Mathf.Rad2Deg;
        magazineSize = gunProfile.magazineSize;
        reloadTime = gunProfile.reloadTime;
        maxReserveAmmo = gunProfile.maxReserveAmmo;
        gunshotVariants = gunProfile.gunshotVariants;
        shotTailClips = gunProfile.tailClips;
        shotTailVolume = gunProfile.tailVolume;
        shotTailDelay = gunProfile.tailDelay;
        reloadSequenceClips = gunProfile.reloadSequenceClips;
    }

    private void CreateHeadshotHitbox()
    {
        if (animator == null || !animator.isHuman) return;

        Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
        if (head != null)
            CreateSphereDamageZone(head, "HeadshotHitbox", new Vector3(0f, 0.08f, 0f), headshotColliderRadius, headshotDamageMultiplier);

        CreateBoneDamageZone(HumanBodyBones.Spine, HumanBodyBones.Chest, "TorsoHitbox", torsoHitboxRadius, torsoDamageMultiplier);
        CreateBoneDamageZone(HumanBodyBones.Chest, HumanBodyBones.Neck, "UpperTorsoHitbox", torsoHitboxRadius * 0.85f, torsoDamageMultiplier);
        CreateBoneDamageZone(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, "LeftArmHitbox", armHitboxRadius, armDamageMultiplier);
        CreateBoneDamageZone(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, "LeftForearmHitbox", armHitboxRadius * 0.8f, armDamageMultiplier);
        CreateBoneDamageZone(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, "RightArmHitbox", armHitboxRadius, armDamageMultiplier);
        CreateBoneDamageZone(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, "RightForearmHitbox", armHitboxRadius * 0.8f, armDamageMultiplier);
        CreateBoneDamageZone(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, "LeftLegHitbox", legHitboxRadius, legDamageMultiplier);
        CreateBoneDamageZone(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, "LeftShinHitbox", legHitboxRadius * 0.85f, legDamageMultiplier);
        CreateBoneDamageZone(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, "RightLegHitbox", legHitboxRadius, legDamageMultiplier);
        CreateBoneDamageZone(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, "RightShinHitbox", legHitboxRadius * 0.85f, legDamageMultiplier);
    }

    private void CreateSphereDamageZone(Transform bone, string zoneName, Vector3 localOffset, float radius, float multiplier)
    {
        Transform zone = bone.Find(zoneName);
        GameObject zoneObject = zone != null ? zone.gameObject : new GameObject(zoneName);
        if (zone == null)
        {
            zoneObject.transform.SetParent(bone, false);
            zoneObject.transform.localPosition = localOffset;
            zoneObject.transform.localRotation = Quaternion.identity;
            zoneObject.transform.localScale = Vector3.one;
        }

        SphereCollider collider = zoneObject.GetComponent<SphereCollider>();
        if (collider == null) collider = zoneObject.AddComponent<SphereCollider>();
        collider.isTrigger = true;
        collider.radius = radius;
        InitializeDamageZone(zoneObject, multiplier);
    }

    private void CreateBoneDamageZone(HumanBodyBones startBone, HumanBodyBones endBone, string zoneName, float radius, float multiplier)
    {
        Transform start = animator.GetBoneTransform(startBone);
        Transform end = animator.GetBoneTransform(endBone);
        if (start == null || end == null) return;

        Transform zone = start.Find(zoneName);
        GameObject zoneObject = zone != null ? zone.gameObject : new GameObject(zoneName);
        if (zone == null)
        {
            zoneObject.transform.SetParent(start, false);
            zoneObject.transform.localScale = Vector3.one;
        }

        Vector3 localDirection = start.InverseTransformDirection(end.position - start.position);
        float segmentLength = localDirection.magnitude;
        if (segmentLength < 0.001f) return;
        zoneObject.transform.localPosition = localDirection * 0.5f;
        zoneObject.transform.localRotation = Quaternion.FromToRotation(Vector3.up, localDirection.normalized);

        CapsuleCollider collider = zoneObject.GetComponent<CapsuleCollider>();
        if (collider == null) collider = zoneObject.AddComponent<CapsuleCollider>();
        collider.isTrigger = true;
        collider.direction = 1;
        collider.radius = radius;
        collider.height = Mathf.Max(segmentLength, radius * 2f);
        InitializeDamageZone(zoneObject, multiplier);
    }

    private void InitializeDamageZone(GameObject zoneObject, float multiplier)
    {
        FPSHeadshotHitbox damageZone = zoneObject.GetComponent<FPSHeadshotHitbox>();
        if (damageZone == null) damageZone = zoneObject.AddComponent<FPSHeadshotHitbox>();
        damageZone.Initialize(this, multiplier);
    }

    /// <summary>Chooses the closest animated damage zone when the root capsule intercepts a hit first.</summary>
    public float GetDamageMultiplierAt(Vector3 hitPoint)
    {
        FPSHeadshotHitbox[] zones = GetComponentsInChildren<FPSHeadshotHitbox>();
        FPSHeadshotHitbox closestZone = null;
        float closestDistanceSqr = float.PositiveInfinity;
        foreach (FPSHeadshotHitbox zone in zones)
        {
            if (zone == null || !zone.isActiveAndEnabled) continue;
            Collider zoneCollider = zone.GetComponent<Collider>();
            if (zoneCollider == null || !zoneCollider.enabled) continue;

            Vector3 closestPoint = zoneCollider.ClosestPoint(hitPoint);
            float distanceSqr = (closestPoint - hitPoint).sqrMagnitude;
            if (distanceSqr < closestDistanceSqr)
            {
                closestDistanceSqr = distanceSqr;
                closestZone = zone;
            }
        }

        return closestZone != null ? closestZone.DamageMultiplier : 1f;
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

        if (Time.deltaTime > 0.0001f)
        {
            _computedVelocity = (transform.position - _prevPosition) / Time.deltaTime;
            _prevPosition = transform.position;
        }

        if (isHostile)
        {
            UpdateAI();
        }

        UpdateIK();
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
        if (playerTarget != null && (_playerController != null || _bwPlayerState != null)) return;

        if (playerTarget == null)
        {
            GameObject playerGo = GameObject.FindWithTag("Player");
            if (playerGo != null)
            {
                playerTarget = playerGo.transform;
            }
        }

        if (playerTarget != null)
        {
            if (_playerController == null)
                _playerController = playerTarget.GetComponent<FPSController>();
            if (_bwPlayerState == null)
                _bwPlayerState = playerTarget.GetComponent<Burntwax.PlayerStateMachine>();
        }

        if (playerTarget == null)
        {
#if UNITY_2023_1_OR_NEWER
            _playerController = FindFirstObjectByType<FPSController>();
            if (_playerController == null)
                _bwPlayerState = FindFirstObjectByType<Burntwax.PlayerStateMachine>();
#else
            _playerController = FindObjectOfType<FPSController>();
            if (_playerController == null)
                _bwPlayerState = FindObjectOfType<Burntwax.PlayerStateMachine>();
#endif
            if (_playerController != null)
                playerTarget = _playerController.transform;
            else if (_bwPlayerState != null)
                playerTarget = _bwPlayerState.transform;
        }
    }

    private Vector3 GetPlayerAimPoint()
    {
        return GetAimPoint(playerTarget);
    }

    private Vector3 GetAimPoint(Transform target)
    {
        if (target == null) return Vector3.zero;

        Collider bodyCollider = target.GetComponent<Collider>();
        if (bodyCollider != null && !bodyCollider.isTrigger)
            return bodyCollider.bounds.center;

        Collider[] childColliders = target.GetComponentsInChildren<Collider>();
        Collider largestBodyCollider = null;
        float largestBoundsVolume = 0f;
        for (int i = 0; i < childColliders.Length; i++)
        {
            Collider candidate = childColliders[i];
            if (candidate == null || candidate.isTrigger) continue;

            Vector3 size = candidate.bounds.size;
            float volume = size.x * size.y * size.z;
            if (volume > largestBoundsVolume)
            {
                largestBoundsVolume = volume;
                largestBodyCollider = candidate;
            }
        }

        return largestBodyCollider != null
            ? largestBodyCollider.bounds.center
            : target.position + targetOffset;
    }

    // ── AI State Machine ─────────────────────────────────────────────────────
    private void UpdateAI()
    {
        bool seesPlayer = CanSeePlayer();

        if (seesPlayer && playerTarget != null)
        {
            _lastKnownPosition = playerTarget.position;
            _lastKnownAimPosition = GetPlayerAimPoint();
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
            case EnemyState.TakeCover:
                UpdateTakeCover(seesPlayer);
                break;
        }

        UpdateAnimator();
    }

    private void SetState(EnemyState newState)
    {
        if (_currentState == newState) return;

        EnemyState oldState = _currentState;
        _currentState = newState;

        if (oldState == EnemyState.TakeCover && newState != EnemyState.TakeCover)
        {
            SetCrouchingAnimation(false);
            _usingPhysicalCover = false;
        }

        // ── Detection flag management ────────────────────────────────────────
        if (newState == EnemyState.Chase && oldState != EnemyState.Chase && oldState != EnemyState.Attack && oldState != EnemyState.TakeCover)
        {
            _isPlayerDetected = true;
            PlaySound(alertClip);
            OnPlayerDetected?.Invoke();
            _eventHub?.RaiseTargetDetected(playerTarget);
        }
        else if (newState == EnemyState.Search || newState == EnemyState.Alert || newState == EnemyState.TakeCover)
        {
            // Remain 'detected' during sweep, cover, and cooldown — NPC is still suspicious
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
                    _eventHub?.RaiseTargetLost(playerTarget);
                }
                break;
        }

        OnStateChanged?.Invoke(newState);
        _eventHub?.RaiseStateChanged(oldState, newState);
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
            float rangedEngagementDistance = GetRangedEngagementDistance();

            // Close into the configured combat distance before stopping to fire.
            if (enableRangedAttack && distToPlayer <= rangedEngagementDistance)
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
                Vector3 chaseDestination = playerTarget.position;
                if (enableRangedAttack)
                {
                    Vector3 toEnemy = transform.position - playerTarget.position;
                    toEnemy.y = 0f;
                    if (toEnemy.sqrMagnitude > 0.001f)
                    {
                        float chaseStandoff = Mathf.Max(attackRange, rangedEngagementDistance - stoppingDistance);
                        chaseDestination += toEnemy.normalized * chaseStandoff;
                    }
                }

                MoveNavTowards(chaseDestination, chaseSpeed);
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

        // Rotate smoothly towards player during combat
        RotateTowards(playerTarget.position);

        // Keep the combat position throughout reload. If the player remains
        // inside detection range, preserve the alert and lost-sight grace timer;
        // if they leave range, let that timer advance while the weapon reloads.
        if (_isReloading)
        {
            Vector3 reloadAimPoint = GetPlayerAimPoint();
            bool playerInRange = Vector3.Distance(transform.position + eyeOffset, reloadAimPoint)
                <= detectionRadius;

            if (seesPlayer || playerInRange)
            {
                _loseSightTimer = 0f;
                _isPlayerDetected = true;
            }
            else
            {
                _loseSightTimer += Time.deltaTime;
            }

            StopNavMovement();
            return;
        }

        float distToPlayer = Vector3.Distance(transform.position, playerTarget.position);

        // Brief grace period before abandoning Attack when player ducks behind cover
        if (!seesPlayer)
        {
            _loseSightTimer += Time.deltaTime;
            if (_loseSightTimer >= loseSightGraceTime)
            {
                _loseSightTimer = 0f;
                SetState(EnemyState.Chase);
            }
            return;
        }
        _loseSightTimer = 0f;

        float rangedEngagementDistance = GetRangedEngagementDistance();
        if (enableRangedAttack && holdPositionWhileShooting && distToPlayer > rangedEngagementDistance)
        {
            SetState(EnemyState.Chase);
            return;
        }

        // ── Melee: close range ────────────────────────────────────────────────
        if (distToPlayer <= attackRange)
        {
            StopNavMovement();
            if (Time.time >= _nextAttackTime)
            {
                _nextAttackTime = Time.time + attackRate;
                ExecuteAttack();
            }
            return;
        }

        // ── Ranged gun: hold position (or tactical strafe) + shoot ─────────────
        if (enableRangedAttack && distToPlayer <= rangedRange)
        {
            if (holdPositionWhileShooting)
            {
                if (distToPlayer < minCombatDistance)
                {
                    // Only step back if player rushes inside minimum combat distance
                    Vector3 backDir = (transform.position - playerTarget.position);
                    backDir.y = 0f;
                    if (backDir.sqrMagnitude > 0.001f)
                    {
                        MoveStep(backDir.normalized * (strafeSpeed * Time.deltaTime));
                    }
                }
                else
                {
                    StopNavMovement();
                }
            }
            else if (enableCombatStrafe)
            {
                UpdateCombatStrafe(distToPlayer);
            }
            else
            {
                StopNavMovement();
            }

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

    private float GetRangedEngagementDistance()
    {
        if (!holdPositionWhileShooting)
        {
            return rangedRange;
        }

        return Mathf.Max(attackRange, rangedRange - 0.25f);
    }

    private void UpdateCombatStrafe(float distToPlayer)
    {
        _strafeTimer -= Time.deltaTime;
        if (_strafeTimer <= 0f)
        {
            _strafeTimer = Random.Range(strafeInterval * 0.6f, strafeInterval * 1.4f);
            _strafeDir = -_strafeDir;
        }

        Vector3 moveDir = transform.right * _strafeDir;

        if (distToPlayer < minCombatDistance)
        {
            moveDir -= transform.forward * 0.8f;
        }
        else if (distToPlayer > preferredCombatDistance + 1.5f)
        {
            moveDir += transform.forward * 0.6f;
        }

        moveDir.y = 0f;
        if (moveDir.sqrMagnitude < 0.001f) return;
        moveDir.Normalize();

        Vector3 step = moveDir * (strafeSpeed * Time.deltaTime);
        MoveStep(step);
    }

    private void MoveStep(Vector3 step)
    {
        if (_navAgent != null && _navAgent.isActiveAndEnabled && _navAgent.isOnNavMesh)
        {
            _navAgent.updateRotation = false;
            _navAgent.Move(step);
        }
        else if (_characterController != null && _characterController.enabled)
        {
            _characterController.Move(step + Vector3.down * (9.81f * Time.deltaTime));
        }
        else
        {
            transform.position += step;
        }
    }

    // ── Cover Mechanic ───────────────────────────────────────────────────────
    private bool TryEnterCover()
    {
        if (!enableCover || Time.time < _nextCoverAllowedTime || playerTarget == null)
            return false;

        if (TryFindCoverPosition(out Vector3 coverPos))
        {
            _coverPosition = coverPos;
            _hasReachedCover = false;
            _usingPhysicalCover = true;
            _coverTimer = coverStayDuration;
            _shotsFiredInBurst = 0;
            SetCrouchingAnimation(false);
            SetState(EnemyState.TakeCover);
            return true;
        }

        // If the level has no usable cover nearby, briefly shift to a nearby
        // combat position instead of remaining stationary for the whole fight.
        if (TryFindCombatRepositionPosition(out Vector3 repositionPos))
        {
            _coverPosition = repositionPos;
            _hasReachedCover = false;
            _usingPhysicalCover = false;
            _coverTimer = coverStayDuration;
            _shotsFiredInBurst = 0;
            SetCrouchingAnimation(false);
            SetState(EnemyState.TakeCover);
            return true;
        }

        return false;
    }

    private void SetCrouchingAnimation(bool crouching)
    {
        if (animator == null || string.IsNullOrEmpty(crouchBoolParam)) return;

        int parameterHash = Animator.StringToHash(crouchBoolParam);
        foreach (AnimatorControllerParameter parameter in animator.parameters)
        {
            if (parameter.nameHash == parameterHash && parameter.type == AnimatorControllerParameterType.Bool)
            {
                animator.SetBool(parameterHash, crouching);
                return;
            }
        }
    }

    private bool TryFindCombatRepositionPosition(out Vector3 bestPosition)
    {
        bestPosition = transform.position;
        if (playerTarget == null) return false;

        Vector3 toPlayer = playerTarget.position - transform.position;
        toPlayer.y = 0f;
        if (toPlayer.sqrMagnitude < 0.01f) toPlayer = transform.forward;
        toPlayer.Normalize();

        Vector3 lateral = Vector3.Cross(Vector3.up, toPlayer).normalized;
        Vector3[] directions = UnityEngine.Random.value < 0.5f
            ? new[] { lateral, -lateral, -toPlayer, (lateral - toPlayer).normalized, (-lateral - toPlayer).normalized }
            : new[] { -lateral, lateral, -toPlayer, (-lateral - toPlayer).normalized, (lateral - toPlayer).normalized };
        float[] distances = { 2.5f, 3.5f };
        float maxEngagementDistance = rangedRange > 0f ? rangedRange * 0.9f : preferredCombatDistance + 2f;

        for (int d = 0; d < directions.Length; d++)
        {
            for (int r = 0; r < distances.Length; r++)
            {
                Vector3 candidate = transform.position + directions[d] * distances[r];
                candidate.y = transform.position.y;

                if (_navAgent != null && _navAgent.isActiveAndEnabled && _navAgent.isOnNavMesh)
                {
                    if (!NavMesh.SamplePosition(candidate, out NavMeshHit navHit, 2f, agentAreaMask))
                        continue;

                    candidate = navHit.position;
                    NavMeshPath path = new NavMeshPath();
                    if (!NavMesh.CalculatePath(transform.position, candidate, agentAreaMask, path) ||
                        path.status != NavMeshPathStatus.PathComplete)
                        continue;
                }

                float playerDistance = Vector3.Distance(candidate, playerTarget.position);
                if (playerDistance < minCombatDistance || playerDistance > maxEngagementDistance)
                    continue;

                if (Vector3.Distance(transform.position, candidate) < 1.5f)
                    continue;

                bestPosition = candidate;
                return true;
            }
        }

        return false;
    }

    private bool TryFindCoverPosition(out Vector3 bestCoverPos)
    {
        bestCoverPos = transform.position;
        if (playerTarget == null) return false;

        Vector3 playerEye = GetPlayerAimPoint();
        Collider[] hits = Physics.OverlapSphere(transform.position, coverSearchRadius, coverMask, QueryTriggerInteraction.Ignore);

        float bestScore = float.MaxValue;
        bool found = false;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i];
            if (col == null) continue;
            if (col.transform == transform || col.transform.IsChildOf(transform)) continue;
            if (col.GetComponentInParent<FPSEnemy>() != null) continue;
            if (col.transform == playerTarget || col.transform.IsChildOf(playerTarget)) continue;
            if (col.bounds.size.y < 0.7f) continue; // Ignore flat floors/planes

            Vector3 closest = col.ClosestPoint(transform.position);
            Vector3 awayFromPlayer = (closest - playerTarget.position);
            awayFromPlayer.y = 0f;
            if (awayFromPlayer.sqrMagnitude < 0.01f) continue;
            awayFromPlayer.Normalize();

            Vector3 lateral = Vector3.Cross(Vector3.up, awayFromPlayer).normalized;
            Vector3[] candidates = new Vector3[]
            {
                closest + awayFromPlayer * 1.15f,
                closest + awayFromPlayer * 1.15f + lateral * 1.0f,
                closest + awayFromPlayer * 1.15f - lateral * 1.0f
            };

            for (int c = 0; c < candidates.Length; c++)
            {
                Vector3 candidate = new Vector3(candidates[c].x, transform.position.y, candidates[c].z);

                if (_navAgent != null && _navAgent.isActiveAndEnabled && _navAgent.isOnNavMesh)
                {
                    if (NavMesh.SamplePosition(candidate, out NavMeshHit navHit, 2.0f, agentAreaMask))
                    {
                        candidate = navHit.position;
                    }
                    else
                    {
                        continue;
                    }
                }

                // Verify candidate actually blocks line of sight from player
                Vector3 candidateEye = candidate + eyeOffset;
                if (!Physics.Linecast(candidateEye, playerEye, sightMask, QueryTriggerInteraction.Ignore))
                {
                    continue; // Exposed to player — not valid cover
                }

                float dist = Vector3.Distance(transform.position, candidate);
                if (dist < bestScore)
                {
                    bestScore = dist;
                    bestCoverPos = candidate;
                    found = true;
                }
            }
        }

        return found;
    }

    private void UpdateTakeCover(bool seesPlayer)
    {
        if (playerTarget == null)
        {
            SetCrouchingAnimation(false);
            SetState(EnemyState.Patrol);
            return;
        }

        if (!_hasReachedCover)
        {
            MoveNavTowards(_coverPosition, chaseSpeed, facePlayer: true);
            float dist = Vector3.Distance(
                new Vector3(transform.position.x, 0f, transform.position.z),
                new Vector3(_coverPosition.x, 0f, _coverPosition.z)
            );
            if (dist <= 0.75f || HasReachedSearchPoint(_coverPosition))
            {
                _hasReachedCover = true;
                StopNavMovement();
                SetCrouchingAnimation(_usingPhysicalCover);
            }
            return;
        }

        // Hold briefly behind cover or at the temporary combat reposition point.
        StopNavMovement();
        RotateTowards(playerTarget.position);

        if (_isReloading) return; // Wait until reload finishes

        _coverTimer -= Time.deltaTime;
        if (_coverTimer <= 0f)
        {
            _nextCoverAllowedTime = Time.time + coverCooldown;
            SetCrouchingAnimation(false);
            _usingPhysicalCover = false;
            SetState(seesPlayer ? EnemyState.Attack : EnemyState.Chase);
        }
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

        FPSAreaDamageHitbox areaHitbox = GetComponent<FPSAreaDamageHitbox>();
        if (areaHitbox != null)
        {
            areaHitbox.PerformHit(attackDamage, attackRange);
        }
        else if (playerTarget != null)
        {
            IDamageable playerDamageable = playerTarget.GetComponentInParent<IDamageable>();
            if (playerDamageable != null)
            {
                Vector3 hitPoint = GetPlayerAimPoint();
                Vector3 hitNormal = (playerTarget.position - transform.position).normalized;
                playerDamageable.TakeDamage(attackDamage, hitPoint, hitNormal);
            }
            else
            {
                Burntwax.PlayerHealth bwHealth = playerTarget.GetComponentInParent<Burntwax.PlayerHealth>();
                if (bwHealth != null)
                {
                    bwHealth.TakeDamage(attackDamage);
                }
            }
        }

        OnAttack?.Invoke();
        _eventHub?.RaiseAttackStarted();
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

        AudioClip clipToPlay = PickRandomClip(gunshotVariants);
        if (clipToPlay == null)
            clipToPlay = _activeFireClip != null ? _activeFireClip : (gunshotClip != null ? gunshotClip : attackClip);
        PlaySound(clipToPlay);
        if (shotTailClips != null && shotTailClips.Length > 0)
            StartCoroutine(PlayShotTail());

        // Muzzle flash particle effect on the weapon (with children: Flash, Sparks, Fire, Smoke)
        if (_activeMuzzleFlash != null)
        {
            _activeMuzzleFlash.Play(true);
        }

        // Give the enemy weapon a sharp impulse into its own damped spring recoil.
        if (enableWeaponKick && _spawnedWeapon != null)
        {
            Vector3 shotPositionKick = new Vector3(
                Random.Range(-0.004f, 0.004f),
                kickUpY,
                -kickBackZ
            );
            Vector3 shotRotationKick = new Vector3(
                -kickRotX,
                Random.Range(-1.2f, 1.2f),
                0f
            );
            _weaponRecoilPositionVelocity += shotPositionKick * weaponRecoilImpulse;
            _weaponRecoilRotationVelocity += shotRotationKick * weaponRecoilImpulse;
        }

        if (animator != null && !string.IsNullOrEmpty(attackTriggerParam))
        {
            animator.SetTrigger(attackTriggerParam);
        }

        // Precise spawn position: tip of the weapon's barrel (MuzzlePoint)
        Vector3 spawnPos = _activeMuzzleTransform != null
            ? _activeMuzzleTransform.position
            : transform.TransformPoint(muzzleOffset);

        Vector3 targetPos = GetPlayerAimPoint();
        Vector3 dir       = targetPos - spawnPos;

        if (dir.sqrMagnitude < 0.001f) dir = transform.forward;
        dir.Normalize();

        if (rangedAimSpread > 0.01f)
        {
            Quaternion spreadRot = Quaternion.Euler(
                Random.Range(-rangedAimSpread, rangedAimSpread),
                Random.Range(-rangedAimSpread, rangedAimSpread),
                0f
            );
            dir = (spreadRot * dir).normalized;
        }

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
        _eventHub?.RaiseAttackStarted();
        OnAttackDealt?.Invoke(rangedDamage);

        _shotsFiredInBurst++;

        if (_currentAmmo <= 0)
        {
            StartReload();
        }
        else if (enableCover && shotsBeforeCover > 0 && _shotsFiredInBurst >= shotsBeforeCover)
        {
            TryEnterCover();
        }
    }

    private void StartReload()
    {
        if (_isReloading || _currentReserveAmmo <= 0 || _currentAmmo >= magazineSize) return;
        _isReloading = true;
        _eventHub?.RaiseReloadStarted();
        _reloadTimer = reloadTime;

        if (animator != null && !string.IsNullOrEmpty(reloadBoolParam))
        {
            animator.SetBool(reloadBoolParam, true);
        }

        if (reloadSequenceClips != null && reloadSequenceClips.Length > 0)
        {
            StartCoroutine(PlayReloadSequence());
        }
        else
        {
            AudioClip clip = _activeReloadClip != null ? _activeReloadClip : reloadClip;
            if (clip != null) PlaySound(clip);
        }

        if (enableCover && _currentState == EnemyState.Attack)
        {
            TryEnterCover();
        }
    }

    private IEnumerator PlayShotTail()
    {
        yield return new WaitForSeconds(shotTailDelay);
        AudioClip clip = PickRandomClip(shotTailClips);
        if (clip == null) yield break;

        if (audioSource != null)
            audioSource.PlayOneShot(clip, shotTailVolume);
        else
            AudioSource.PlayClipAtPoint(clip, transform.position, shotTailVolume);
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

    private static AudioClip PickRandomClip(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return null;
        return clips[Random.Range(0, clips.Length)];
    }

    // ── Weapon Helper Methods ────────────────────────────────────────────────
    private void InitializeWeapon()
    {
        _currentAmmo = magazineSize;
        _currentReserveAmmo = maxReserveAmmo;

        if (weaponHolder == null)
        {
            Transform existingHolder = transform.Find("WeaponHolder");
            if (existingHolder != null)
            {
                weaponHolder = existingHolder;
            }
            else if (attachWeaponToRightHand && animator != null && animator.isHuman)
            {
                Transform rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
                if (rightHand != null)
                {
                    Transform handHolder = rightHand.Find("WeaponHolder");
                    if (handHolder != null)
                    {
                        weaponHolder = handHolder;
                    }
                    else
                    {
                        GameObject holderGo = new GameObject("WeaponHolder");
                        holderGo.transform.SetParent(rightHand, false);
                        holderGo.transform.localPosition = weaponHandOffset;
                        holderGo.transform.localRotation = Quaternion.Euler(weaponHandEuler);
                        holderGo.transform.localScale = weaponHandScale;
                        weaponHolder = holderGo.transform;
                    }
                }
            }

            if (weaponHolder == null)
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
            weaponPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Burntwax Collective/Burntwax FPS Engine/Prefabs/Weapons/SMG.prefab");
            if (weaponPrefab == null)
                weaponPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/FPS/Prefabs/Pistol.prefab");
            if (weaponPrefab == null)
                weaponPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Weapon.prefab");
#endif
        }

        if (projectileImpactPrefab == null)
        {
#if UNITY_EDITOR
            projectileImpactPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Burntwax Collective/Burntwax FPS Engine/Prefabs/VFX/Impact Sparks.prefab");
#endif
        }

        if (weaponPrefab != null && weaponHolder != null)
        {
            _spawnedWeapon = Instantiate(weaponPrefab, weaponHolder);
            _spawnedWeapon.transform.localPosition = Vector3.zero;
            _spawnedWeapon.transform.localRotation = Quaternion.identity;

            // Remove player-only camera impulse on enemy weapon
            Component impulse = _spawnedWeapon.GetComponent("CinemachineImpulseSource");
            if (impulse != null) Destroy(impulse);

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
                Transform mp = _spawnedWeapon.transform.Find("ShootPos") ?? _spawnedWeapon.transform.Find("MuzzlePoint");
                if (mp != null) _activeMuzzleTransform = mp;
            }

            if (_activeMuzzleFlash == null)
            {
                _activeMuzzleFlash = _spawnedWeapon.GetComponentInChildren<ParticleSystem>(true);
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
            int ammoNeeded = magazineSize - _currentAmmo;
            int ammoLoaded = Mathf.Min(ammoNeeded, _currentReserveAmmo);
            _currentAmmo += ammoLoaded;
            _currentReserveAmmo -= ammoLoaded;
            _eventHub?.RaiseReloadCompleted();
            if (animator != null && !string.IsNullOrEmpty(reloadBoolParam))
            {
                animator.SetBool(reloadBoolParam, false);
            }
        }
    }

    private void UpdateWeaponVisuals()
    {
        // Integrate a separate damped spring so enemy shots snap and rebound instead of easing linearly.
        if (enableWeaponKick && _spawnedWeapon != null)
        {
            float deltaTime = Mathf.Min(Time.deltaTime, 0.05f);
            float damping = Mathf.Max(0f, weaponRecoilReturn);
            _weaponRecoilPositionVelocity += -_currentWeaponPosRecoil * weaponRecoilSpring * deltaTime;
            _weaponRecoilRotationVelocity += -_currentWeaponRotRecoil * weaponRecoilSpring * deltaTime;
            float dampingFactor = Mathf.Exp(-damping * deltaTime);
            _weaponRecoilPositionVelocity *= dampingFactor;
            _weaponRecoilRotationVelocity *= dampingFactor;
            _currentWeaponPosRecoil += _weaponRecoilPositionVelocity * deltaTime;
            _currentWeaponRotRecoil += _weaponRecoilRotationVelocity * deltaTime;

            if (_currentWeaponPosRecoil.magnitude > maxWeaponKickDistance)
            {
                _currentWeaponPosRecoil = _currentWeaponPosRecoil.normalized * maxWeaponKickDistance;
                _weaponRecoilPositionVelocity = Vector3.zero;
            }

            Vector3 limitedRotation = new Vector3(
                Mathf.Clamp(_currentWeaponRotRecoil.x, -maxWeaponKickRotation, maxWeaponKickRotation),
                Mathf.Clamp(_currentWeaponRotRecoil.y, -maxWeaponKickRotation * 0.5f, maxWeaponKickRotation * 0.5f),
                Mathf.Clamp(_currentWeaponRotRecoil.z, -maxWeaponKickRotation * 0.5f, maxWeaponKickRotation * 0.5f));
            if (limitedRotation != _currentWeaponRotRecoil)
            {
                _currentWeaponRotRecoil = limitedRotation;
                _weaponRecoilRotationVelocity = Vector3.zero;
            }

            _spawnedWeapon.transform.localPosition = _defaultWeaponLocalPos + _currentWeaponPosRecoil;
            _spawnedWeapon.transform.localRotation = _defaultWeaponLocalRot * Quaternion.Euler(_currentWeaponRotRecoil);
        }

        // Aim weapon holder smoothly at player when in combat (only when not attached to animated hand bone)
        bool isHandAttached = attachWeaponToRightHand && animator != null && animator.isHuman;
        Transform aimTransform = _externalAimTarget != null ? _externalAimTarget : playerTarget;
        if (!isHandAttached && weaponHolder != null && aimTransform != null && (_currentState == EnemyState.Attack || _currentState == EnemyState.Chase || _currentState == EnemyState.TakeCover))
        {
            Vector3 aimTarget = GetAimPoint(aimTransform);
            Vector3 aimDir    = (aimTarget - weaponHolder.position).normalized;
            if (aimDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(aimDir);
                weaponHolder.rotation = Quaternion.Slerp(weaponHolder.rotation, targetRot, manualRotationSpeed * 1.5f * Time.deltaTime);
            }
        }
        else if (!isHandAttached && weaponHolder != null)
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
        Vector3 targetPos = GetPlayerAimPoint();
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
    private void MoveNavTowards(Vector3 destination, float speed, bool facePlayer = false)
    {
        if (_navAgent != null && _navAgent.isActiveAndEnabled && _navAgent.isOnNavMesh)
        {
            _navAgent.isStopped = false;
            _navAgent.updateRotation = !facePlayer;
            _navAgent.speed = speed;
            _navAgent.stoppingDistance = stoppingDistance;

            if (facePlayer && playerTarget != null)
            {
                RotateTowards(playerTarget.position);
            }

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
            RotateTowards(facePlayer && playerTarget != null ? playerTarget.position : destination);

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

        Vector3 worldVel = (_navAgent != null && _navAgent.isActiveAndEnabled && _navAgent.isOnNavMesh && _navAgent.velocity.sqrMagnitude > 0.01f)
            ? _navAgent.velocity
            : _computedVelocity;

        worldVel.y = 0f;
        float speed = worldVel.magnitude;

        if (!string.IsNullOrEmpty(patrolSpeedParam))
            animator.SetFloat(patrolSpeedParam, speed, 0.1f, Time.deltaTime);

        float normDenom = Mathf.Max(0.1f, chaseSpeed);
        Vector3 localVel = transform.InverseTransformDirection(worldVel) / normDenom;

        if (!string.IsNullOrEmpty(moveXParam))
            animator.SetFloat(moveXParam, Mathf.Clamp(localVel.x, -1f, 1f), 0.1f, Time.deltaTime);

        if (!string.IsNullOrEmpty(moveZParam))
            animator.SetFloat(moveZParam, Mathf.Clamp(localVel.z, -1f, 1f), 0.1f, Time.deltaTime);

        if (!string.IsNullOrEmpty(chaseBoolParam))
            animator.SetBool(chaseBoolParam, _currentState == EnemyState.Chase);
    }

    private void UpdateIK()
    {
        if (!enableIK || _ikRelay == null || _isDead) return;

        Transform aimTransform = _externalAimTarget != null ? _externalAimTarget : playerTarget;
        Vector3 aimTarget = aimTransform != null
            ? GetAimPoint(aimTransform)
            : (_hasLastKnownPosition ? _lastKnownAimPosition : transform.position + transform.forward * 5f + eyeOffset);

        bool isReloading = _isReloading;
        float lookWeight = 0f;
        float handWeight = 0f;

        switch (_currentState)
        {
            case EnemyState.Idle:
                handWeight = isReloading ? 0f : 0.6f;
                break;
            case EnemyState.Attack:
                lookWeight = 1f;
                handWeight = isReloading ? 0f : 0.85f;
                break;
            case EnemyState.Chase:
                lookWeight = 0.85f;
                handWeight = isReloading ? 0f : 0.45f;
                break;
            case EnemyState.TakeCover:
                lookWeight = 0.85f;
                handWeight = isReloading ? 0f : 0.45f;
                break;
            case EnemyState.Search:
            case EnemyState.Alert:
                lookWeight = 0.5f;
                handWeight = 0f;
                break;
        }

        if (!enableWeaponHandIK)
            handWeight = 0f;

        _ikRelay.SetIKState(aimTarget, lookWeight, handWeight);
    }

    // ── IDamageable ──────────────────────────────────────────────────────────
    public void TakeDamage(float damage)
    {
        TakeDamage(damage, transform.position + Vector3.up, -transform.forward);
    }

    /// <summary>Entry point for weapons in separate assemblies that cannot reference this controller directly.</summary>
    public void ApplyGunDamageFromHit(float damage, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (_isDead || damage <= 0f) return;
        TakeDamage(damage * GetDamageMultiplierAt(hitPoint), hitPoint, hitNormal);
    }

    public void TakeDamage(float damage, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (_isDead) return;

        currentHealth -= damage;
        _lastHitImpulseDir = (-hitNormal).sqrMagnitude > 0.001f ? (-hitNormal).normalized : -transform.forward;
        Debug.Log($"[{name}] took {damage} damage. HP: {currentHealth}/{maxHealth}");

        // Hit marker feedback
        FPSHUD.Instance?.ShowHitMarker();

        // Hit flash
        SetRenderersColor(Color.white);
        _flashTimer = 0.08f;

        // Hit reaction animation (throttled)
        if (animator != null && !string.IsNullOrEmpty(hitTriggerParam) && Time.time >= _nextHitReactionTime)
        {
            _nextHitReactionTime = Time.time + hitReactionCooldown;
            animator.SetTrigger(hitTriggerParam);
        }

        // Spawn hit particles
        SpawnHitEffect(hitPoint, hitNormal);

        PlaySound(hurtClip);
        OnDamaged?.Invoke(damage);
        _eventHub?.RaiseDamaged(damage);

        // Alert hostile NPC to player when damaged
        if (isHostile && _currentState != EnemyState.Dead)
        {
            if (playerTarget != null)
            {
                _lastKnownPosition = playerTarget.position;
                _lastKnownAimPosition = GetPlayerAimPoint();
                _hasLastKnownPosition = true;
            }
            _eventHub?.RaiseTargetDetected(playerTarget);
            SetState(EnemyState.Chase);
        }

        if (currentHealth <= 0f)
            Die();
    }

    /// <summary>
    /// Alerts this NPC to investigate or pursue a target position (e.g. called by nearby allies).
    /// </summary>
    public void AlertToPosition(Vector3 worldPos)
    {
        if (_isDead || !isHostile) return;
        if (_currentState == EnemyState.Chase || _currentState == EnemyState.Attack) return;

        _lastKnownPosition = worldPos;
        _lastKnownAimPosition = worldPos;
        _hasLastKnownPosition = true;
        SetState(EnemyState.Chase);
    }

    private void AlertNearbyAllies(Vector3 alertPos)
    {
        if (alertAlliesRadius <= 0f) return;

        FPSEnemy[] allEnemies = FindObjectsByType<FPSEnemy>(FindObjectsSortMode.None);
        float radiusSqr = alertAlliesRadius * alertAlliesRadius;
        for (int i = 0; i < allEnemies.Length; i++)
        {
            FPSEnemy ally = allEnemies[i];
            if (ally == null || ally == this || ally._isDead || !ally.isHostile) continue;
            if ((ally.transform.position - transform.position).sqrMagnitude <= radiusSqr)
            {
                ally.AlertToPosition(alertPos);
            }
        }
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
        _eventHub?.RaiseDied();
        SummonConfiguredItem();

        if (_ikRelay != null)
        {
            _ikRelay.SetIKState(transform.position, 0f, 0f);
            _ikRelay.enabled = false;
        }

        if (animator != null)
        {
            // Disable Animator so ragdoll bones take over (or keep pose if no ragdoll)
            if (_ragdollBodies.Count > 0)
            {
                animator.enabled = false;
            }
            else
            {
                if (!string.IsNullOrEmpty(dieTriggerParam))
                    animator.SetTrigger(dieTriggerParam);
                animator.speed = 0f;
            }
        }

        // Disable AI NavMesh navigation
        if (_navAgent != null)
        {
            if (_navAgent.enabled && _navAgent.isOnNavMesh)
            {
                _navAgent.isStopped = true;
                _navAgent.ResetPath();
            }

            _navAgent.enabled = false;
        }

        if (_characterController != null)
        {
            _characterController.enabled = false;
        }

        SetRenderersColor(new Color(0.25f, 0.25f, 0.25f));

        // Hide floating WorldLabel on death so it doesn't clutter the corpse
        WorldLabel worldLabel = GetComponentInChildren<WorldLabel>();
        if (worldLabel != null)
        {
            worldLabel.gameObject.SetActive(false);
        }

        if (_ragdollBodies.Count > 0)
        {
            // Disable root capsule collider so it doesn't fight or prop up the ragdoll
            Collider rootCol = GetComponent<Collider>();
            if (rootCol != null) rootCol.enabled = false;

            SetRagdollEnabled(true);

            Vector3 impulseDir = _lastHitImpulseDir.sqrMagnitude > 0.001f ? _lastHitImpulseDir : -transform.forward;
            if (_ragdollHipsRb != null)
            {
                _ragdollHipsRb.AddForce(impulseDir * 120f + Vector3.up * 30f, ForceMode.Impulse);
            }

            if (allowLooting)
            {
                StartCoroutine(SettleRagdollRoutine(2.5f));
                if (destroyDelay > 0f)
                {
                    Destroy(gameObject, Mathf.Max(destroyDelay, 30f));
                }
            }
            else if (destroyDelay > 0f)
            {
                Destroy(gameObject, destroyDelay);
            }
        }
        else
        {
            // Fallback for non-ragdoll enemies
            transform.position += Vector3.up * 0.05f;
            Rigidbody rb = GetComponent<Rigidbody>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody>();
            rb.mass = 70f;
            rb.linearDamping = 2.5f;
            rb.angularDamping = 5.0f;
            rb.isKinematic = false;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.AddForceAtPosition(-transform.forward * 140f, transform.position + Vector3.up * 1.35f, ForceMode.Impulse);

            if (allowLooting)
            {
                Collider col = GetComponent<Collider>();
                if (col != null) col.enabled = true;
                StartCoroutine(SettleCorpseRoutine(rb, 1.5f));
                if (destroyDelay > 0f) Destroy(gameObject, Mathf.Max(destroyDelay, 30f));
            }
            else
            {
                Collider col = GetComponent<Collider>();
                if (col != null) col.enabled = false;
                rb.isKinematic = true;
                if (destroyDelay > 0f) Destroy(gameObject, destroyDelay);
            }
        }
    }

    private void CacheRagdoll()
    {
        _ragdollBodies.Clear();
        _ragdollColliders.Clear();
        _ragdollHipsRb = null;

        if (animator == null) return;

        Transform hips = animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.Hips) : null;
        Rigidbody[] bodies = animator.GetComponentsInChildren<Rigidbody>(true);
        for (int i = 0; i < bodies.Length; i++)
        {
            if (bodies[i] == null) continue;
            _ragdollBodies.Add(bodies[i]);
            if (hips != null && bodies[i].transform == hips)
                _ragdollHipsRb = bodies[i];
        }
        if (_ragdollHipsRb == null && _ragdollBodies.Count > 0)
            _ragdollHipsRb = _ragdollBodies[0];

        Collider[] cols = animator.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            if (cols[i] == null) continue;
            _ragdollColliders.Add(cols[i]);
        }

        if (_ragdollBodies.Count > 0)
        {
            SetRagdollEnabled(false);
        }
    }

    private void SetRagdollEnabled(bool enabled)
    {
        for (int i = 0; i < _ragdollBodies.Count; i++)
        {
            Rigidbody rb = _ragdollBodies[i];
            if (rb == null) continue;
            rb.isKinematic = !enabled;
            rb.detectCollisions = enabled;
            if (enabled)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        for (int i = 0; i < _ragdollColliders.Count; i++)
        {
            Collider col = _ragdollColliders[i];
            if (col == null) continue;
            col.enabled = enabled;
        }
    }

    private IEnumerator SettleRagdollRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        for (int i = 0; i < _ragdollBodies.Count; i++)
        {
            Rigidbody rb = _ragdollBodies[i];
            if (rb == null) continue;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }
    }

    private IEnumerator SettleCorpseRoutine(Rigidbody rb, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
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
            if (_flashTimer <= 0f && !_isDead)
            {
                RestoreRenderersColor();
            }
        }
    }

    private void CacheBodyRenderers()
    {
        _bodyRenderers.Clear();
        _originalColors.Clear();

        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null) continue;
            if (r is ParticleSystemRenderer || r is TrailRenderer || r is LineRenderer) continue;
            if (r.GetComponent<TMPro.TMP_Text>() != null) continue;

            _bodyRenderers.Add(r);
            Color orig = Color.white;
            if (r.sharedMaterial != null)
            {
                if (r.sharedMaterial.HasProperty("_BaseColor"))
                    orig = r.sharedMaterial.GetColor("_BaseColor");
                else if (r.sharedMaterial.HasProperty("_Color"))
                    orig = r.sharedMaterial.GetColor("_Color");
            }
            _originalColors.Add(orig);
        }
    }

    private void SetRenderersColor(Color color)
    {
        for (int i = 0; i < _bodyRenderers.Count; i++)
        {
            Renderer r = _bodyRenderers[i];
            if (r == null || r.material == null) continue;
            if (r.material.HasProperty("_BaseColor"))
                r.material.SetColor("_BaseColor", color);
            else if (r.material.HasProperty("_Color"))
                r.material.SetColor("_Color", color);
        }
    }

    private void RestoreRenderersColor()
    {
        for (int i = 0; i < _bodyRenderers.Count; i++)
        {
            Renderer r = _bodyRenderers[i];
            if (r == null || r.material == null) continue;
            Color orig = i < _originalColors.Count ? _originalColors[i] : Color.white;
            if (r.material.HasProperty("_BaseColor"))
                r.material.SetColor("_BaseColor", orig);
            else if (r.material.HasProperty("_Color"))
                r.material.SetColor("_Color", orig);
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

        int ammoReward = summonItemProfile != null ? summonItemProfile.ammoAmountOnLoot : lootAmmoAmount;
        if (ammoReward > 0)
        {
            FPSWeaponManager wm = interactor != null ? interactor.GetComponent<FPSWeaponManager>() : null;
            if (wm == null && playerTarget != null)
                wm = playerTarget.GetComponent<FPSWeaponManager>();

            if (wm != null && wm.CurrentWeapon != null)
            {
                wm.CurrentWeapon.AddAmmo(ammoReward);
                Debug.Log($"[FPSEnemy] Looted {ammoReward} ammo into {wm.CurrentWeapon.WeaponName}.");
            }
        }

        string itemId = summonItemProfile != null ? summonItemProfile.itemId : lootItemId;
        if (!string.IsNullOrEmpty(itemId) && FPSInventory.Instance != null &&
            (summonItemProfile == null || summonItemProfile.addItemToInventoryOnLoot))
        {
            string displayName = summonItemProfile != null ? summonItemProfile.displayName : lootItemDisplayName;
            Sprite icon = summonItemProfile != null ? summonItemProfile.icon : lootItemIcon;
            int quantity = summonItemProfile != null ? summonItemProfile.itemQuantity : lootItemQuantity;
            FPSInventory.Instance.AddItem(itemId, displayName, icon, quantity);
            Debug.Log($"[FPSEnemy] Looted {displayName} into inventory.");
        }

        PlaySound(lootClip);
        OnLooted?.Invoke();
        _eventHub?.RaiseLooted();
    }

    private void SummonConfiguredItem()
    {
        if (summonItemProfile == null || !summonItemProfile.summonOnDeath || summonItemProfile.summonPrefab == null)
        {
            return;
        }

        int count = Mathf.Max(1, summonItemProfile.summonCount);
        for (int i = 0; i < count; i++)
        {
            Vector3 spread = count > 1
                ? new Vector3(Random.Range(-0.35f, 0.35f), 0f, Random.Range(-0.35f, 0.35f))
                : Vector3.zero;
            Instantiate(summonItemProfile.summonPrefab, transform.position + summonItemProfile.spawnOffset + spread,
                summonItemProfile.summonPrefab.transform.rotation);
        }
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
                Gizmos.DrawLine(eyePos, GetPlayerAimPoint());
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
