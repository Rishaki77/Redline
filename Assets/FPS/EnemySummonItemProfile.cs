using UnityEngine;

[CreateAssetMenu(fileName = "Enemy Summon Item Profile", menuName = "FPS/Enemy Summon Item Profile")]
public sealed class EnemySummonItemProfile : ScriptableObject
{
    [Header("World Summon")]
    public GameObject summonPrefab;
    public bool summonOnDeath;
    [Min(1)] public int summonCount = 1;
    public Vector3 spawnOffset = new Vector3(0f, 0.25f, 0f);

    [Header("Corpse Loot")]
    public int ammoAmountOnLoot = 30;
    public bool addItemToInventoryOnLoot;
    public string itemId = "";
    public string displayName = "Supplies";
    public Sprite icon;
    [Min(1)] public int itemQuantity = 1;
}
