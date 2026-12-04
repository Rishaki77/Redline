using UnityEngine;

[CreateAssetMenu(fileName = "NPC Loadout Profile", menuName = "FPS/NPC Loadout Profile")]
public sealed class NPCLoadoutProfile : ScriptableObject
{
    public EnemyGunProfile gun;
    public EnemySummonItemProfile summonItem;
    public NPCBehaviorProfile behavior;
}
