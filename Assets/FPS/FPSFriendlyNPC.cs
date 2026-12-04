using System.Collections;
using UnityEngine;
using UnityEngine.AI;

/// <summary>Friendly combatant that seeks and fires at hostile FPSEnemy NPCs.</summary>
[RequireComponent(typeof(FPSEnemy), typeof(NavMeshAgent))]
[DisallowMultipleComponent]
public sealed class FPSFriendlyNPC : MonoBehaviour
{
    [Header("Modular Loadout")]
    [SerializeField] private NPCLoadoutProfile loadoutProfile;

    [Header("Combat")]
    [SerializeField] private float detectionRange = 28f;
    [SerializeField] private float firingRange = 18f;
    [SerializeField] private float damagePerShot = 12f;
    [SerializeField] private float fireInterval = 0.9f;
    [SerializeField] private float projectileSpeed = 60f;
    [SerializeField] private float projectileLifetime = 3f;
    [SerializeField] private float aimHeight = 1.25f;
    [SerializeField] private float aimSpreadDegrees = 1.5f;
    [SerializeField] private float targetRefreshInterval = 0.35f;
    [SerializeField] private string fireTrigger = "Attack";
    [SerializeField] private AudioClip fireClip;
    [SerializeField] private AudioClip[] fireClips;
    [SerializeField] private AudioClip[] tailClips;
    [SerializeField, Range(0f, 1f)] private float tailVolume = 0.55f;
    [SerializeField, Min(0f)] private float tailDelay = 0.12f;

    private FPSEnemy _self;
    private NavMeshAgent _agent;
    private Animator _animator;
    private AudioSource _audioSource;
    private FPSEnemy _target;
    private NPCEventHub _events;
    private float _nextShotTime;
    private float _nextTargetRefresh;
    private void Awake()
    {
        _self = GetComponent<FPSEnemy>();
        ApplyLoadoutProfile();
        _events = GetComponent<NPCEventHub>();
        _agent = GetComponent<NavMeshAgent>();
        _animator = GetComponentInChildren<Animator>();
        _audioSource = GetComponent<AudioSource>();
        _agent.updateRotation = false;
        _agent.stoppingDistance = Mathf.Max(0.5f, firingRange * 0.75f);
    }

    private void ApplyLoadoutProfile()
    {
        if (loadoutProfile == null) return;
        EnemyGunProfile gun = loadoutProfile.gun;
        NPCBehaviorProfile behavior = loadoutProfile.behavior;
        if (gun != null)
        {
            damagePerShot = gun.damage;
            fireInterval = gun.fireInterval;
            fireClips = gun.gunshotVariants;
            tailClips = gun.tailClips;
            tailDelay = gun.tailDelay;
            tailVolume = gun.tailVolume;
            firingRange = gun.rangedRange;
        }
        if (behavior != null)
        {
            detectionRange = behavior.detectionRadius;
            firingRange = gun != null ? gun.rangedRange : firingRange;
        }
    }

    private void Update()
    {
        if (_self == null || _self.IsDead) return;

        if (Time.time >= _nextTargetRefresh || (_target != null && (_target.IsDead || !_target.IsHostile)))
        {
            _nextTargetRefresh = Time.time + targetRefreshInterval;
            FPSEnemy previousTarget = _target;
            _target = FindTarget();
            if (_events == null) _events = GetComponent<NPCEventHub>();
            if (_target != previousTarget)
            {
                if (_target != null) _events?.RaiseTargetDetected(_target.transform);
                else _events?.RaiseTargetLost(previousTarget != null ? previousTarget.transform : null);
            }
        }

        _self.SetExternalAimTarget(_target != null ? _target.transform : null);

        if (_target == null)
        {
            if (_agent.isOnNavMesh) _agent.isStopped = true;
            return;
        }

        Vector3 aimPoint = GetAimPoint(_target.transform);
        Vector3 flatDirection = aimPoint - transform.position;
        flatDirection.y = 0f;
        if (flatDirection.sqrMagnitude > 0.001f)
        {
            Quaternion facing = Quaternion.LookRotation(flatDirection.normalized);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, 540f * Time.deltaTime);
        }

        float distance = Vector3.Distance(transform.position, _target.transform.position);
        if (distance > firingRange)
        {
            if (_agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                _agent.SetDestination(_target.transform.position);
            }
            return;
        }

        if (_agent.isOnNavMesh) _agent.isStopped = true;
        if (Time.time >= _nextShotTime && HasLineOfSight(aimPoint))
            FireAt(aimPoint);
    }

    private FPSEnemy FindTarget()
    {
        FPSEnemy best = null;
        float bestDistance = detectionRange;
        FPSEnemy[] enemies = FindObjectsByType<FPSEnemy>(FindObjectsSortMode.None);
        for (int i = 0; i < enemies.Length; i++)
        {
            FPSEnemy candidate = enemies[i];
            if (candidate == null || candidate == _self || candidate.IsDead || !candidate.IsHostile) continue;
            float distance = Vector3.Distance(transform.position, candidate.transform.position);
            if (distance < bestDistance)
            {
                best = candidate;
                bestDistance = distance;
            }
        }
        return best;
    }

    private Vector3 GetAimPoint(Transform target)
    {
        if (target == null) return transform.position;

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
            : target.position + Vector3.up * aimHeight;
    }

    private bool HasLineOfSight(Vector3 aimPoint)
    {
        Vector3 origin = transform.position + Vector3.up * aimHeight;
        Vector3 delta = aimPoint - origin;
        if (!Physics.Raycast(origin, delta.normalized, out RaycastHit hit, delta.magnitude + 0.2f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            return true;
        return hit.collider.GetComponentInParent<FPSEnemy>() == _target;
    }

    private void FireAt(Vector3 aimPoint)
    {
        _nextShotTime = Time.time + Mathf.Max(0.05f, fireInterval);
        _events?.RaiseAttackStarted();
        if (_animator != null && !string.IsNullOrEmpty(fireTrigger) && HasTrigger(_animator, fireTrigger))
            _animator.SetTrigger(fireTrigger);
        AudioClip shot = PickRandomClip(fireClips) ?? fireClip;
        if (_audioSource != null && shot != null) _audioSource.PlayOneShot(shot);
        if (_audioSource != null && tailClips != null && tailClips.Length > 0)
            StartCoroutine(PlayShotTail());

        Vector3 origin = transform.position + Vector3.up * aimHeight + transform.forward * 0.45f;
        Vector3 direction = (aimPoint - origin).normalized;
        direction = Quaternion.Euler(Random.Range(-aimSpreadDegrees, aimSpreadDegrees),
            Random.Range(-aimSpreadDegrees, aimSpreadDegrees), 0f) * direction;
        FPSProjectile.Spawn(transform, origin, direction, damagePerShot, projectileSpeed, projectileLifetime);
    }

    private IEnumerator PlayShotTail()
    {
        yield return new WaitForSeconds(tailDelay);
        AudioClip clip = PickRandomClip(tailClips);
        if (_audioSource != null && clip != null)
            _audioSource.PlayOneShot(clip, tailVolume);
    }

    private static AudioClip PickRandomClip(AudioClip[] clips)
    {
        if (clips == null || clips.Length == 0) return null;
        return clips[Random.Range(0, clips.Length)];
    }

    private static bool HasTrigger(Animator animator, string parameterName)
    {
        foreach (AnimatorControllerParameter parameter in animator.parameters)
            if (parameter.name == parameterName && parameter.type == AnimatorControllerParameterType.Trigger)
                return true;
        return false;
    }
}
