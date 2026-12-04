using UnityEngine;

/// <summary>Base for optional NPC behaviors that react to controller events.</summary>
[RequireComponent(typeof(NPCEventHub))]
public abstract class NPCBehaviorModule : MonoBehaviour
{
    protected NPCEventHub Events { get; set; }
    protected virtual void Awake() => Events = GetComponent<NPCEventHub>();
    protected virtual void OnEnable() => Subscribe();
    protected virtual void OnDisable() => Unsubscribe();
    protected abstract void Subscribe();
    protected abstract void Unsubscribe();
}
