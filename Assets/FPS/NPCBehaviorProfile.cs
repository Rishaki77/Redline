using UnityEngine;

[CreateAssetMenu(fileName = "NPC Behavior Profile", menuName = "FPS/NPC Behavior Profile")]
public sealed class NPCBehaviorProfile : ScriptableObject
{
    [Header("Perception")]
    [Min(0f)] public float detectionRadius = 30f;
    [Range(0f, 360f)] public float fieldOfViewAngle = 110f;
    [Min(0f)] public float closeDetectRadius = 3.5f;
    [Min(0f)] public float searchDuration = 4f;

    [Header("Movement")]
    [Min(0f)] public float chaseSpeed = 5.5f;
    [Min(0f)] public float patrolSpeed = 2.5f;
    [Min(0f)] public float stoppingDistance = 1.8f;

    [Header("Combat Behavior")]
    public bool enableCover = true;
    [Min(0f)] public float coverSearchRadius = 14f;
    [Min(0f)] public float coverStayDuration = 2.2f;
    [Min(0f)] public float squadAlertRadius = 10f;
    [Min(0)] public int shotsBeforeCover = 4;
}
