using UnityEngine;

/// <summary>Behavior module that alerts nearby hostile NPCs when this NPC detects a target or is hit.</summary>
[RequireComponent(typeof(FPSEnemy), typeof(NPCEventHub))]
public sealed class NPCSquadAlertBehavior : NPCBehaviorModule
{
    [SerializeField, Min(0f)] private float radius = 10f;
    private FPSEnemy _owner;

    protected override void Awake()
    {
        base.Awake();
        _owner = GetComponent<FPSEnemy>();
        if (_owner != null) radius = _owner.AlertAlliesRadius;
    }

    protected override void Subscribe()
    {
        if (Events == null) Events = GetComponent<NPCEventHub>();
        Events.TargetDetected += OnTargetDetected;
        Events.Damaged += OnDamaged;
    }

    protected override void Unsubscribe()
    {
        if (Events == null) return;
        Events.TargetDetected -= OnTargetDetected;
        Events.Damaged -= OnDamaged;
    }

    private void OnTargetDetected(Transform target) => AlertAllies(target != null ? target.position : transform.position);
    private void OnDamaged(float amount)
    {
        if (_owner != null && _owner.IsHostile)
            AlertAllies(_owner.transform.position);
    }

    private void AlertAllies(Vector3 position)
    {
        if (_owner == null || !_owner.IsHostile || radius <= 0f) return;
        FPSEnemy[] enemies = FindObjectsByType<FPSEnemy>(FindObjectsSortMode.None);
        float radiusSqr = radius * radius;
        foreach (FPSEnemy ally in enemies)
        {
            if (ally == null || ally == _owner || ally.IsDead || !ally.IsHostile) continue;
            if ((ally.transform.position - transform.position).sqrMagnitude <= radiusSqr)
                ally.AlertToPosition(position);
        }
    }
}
