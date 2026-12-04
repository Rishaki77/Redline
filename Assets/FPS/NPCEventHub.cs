using System;
using UnityEngine;

/// <summary>Typed runtime events emitted by NPC controllers for pluggable behaviors.</summary>
[DisallowMultipleComponent]
public sealed class NPCEventHub : MonoBehaviour
{
    public event Action<EnemyState, EnemyState> StateChanged;
    public event Action<Transform> TargetDetected;
    public event Action<Transform> TargetLost;
    public event Action<float> Damaged;
    public event Action AttackStarted;
    public event Action ReloadStarted;
    public event Action ReloadCompleted;
    public event Action Died;
    public event Action Looted;

    public void RaiseStateChanged(EnemyState previous, EnemyState current) => StateChanged?.Invoke(previous, current);
    public void RaiseTargetDetected(Transform target) => TargetDetected?.Invoke(target);
    public void RaiseTargetLost(Transform target) => TargetLost?.Invoke(target);
    public void RaiseDamaged(float amount) => Damaged?.Invoke(amount);
    public void RaiseAttackStarted() => AttackStarted?.Invoke();
    public void RaiseReloadStarted() => ReloadStarted?.Invoke();
    public void RaiseReloadCompleted() => ReloadCompleted?.Invoke();
    public void RaiseDied() => Died?.Invoke();
    public void RaiseLooted() => Looted?.Invoke();
}
