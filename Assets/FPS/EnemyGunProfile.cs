using UnityEngine;

[CreateAssetMenu(fileName = "Weapon Settings", menuName = "FPS/Shared Weapon Settings")]
public sealed class EnemyGunProfile : ScriptableObject
{
    [Header("Shared Weapon Settings")]
    public string gunName = "Assault Rifle";
    public GameObject weaponPrefab;
    [Min(0f)] public float rangedRange = 120f;
    [Min(0.05f)] public float fireInterval = 0.1f;
    [Min(0f)] public float damage = 25f;
    [Min(1)] public int magazineSize = 30;
    [Min(0f)] public float reloadTime = 1.8f;
    [Min(0)] public int maxReserveAmmo = 180;
    public bool isAutomatic = true;
    [Min(0f)] public float baseSpread = 0.01f;

    [Header("Audio")]
    public AudioClip[] gunshotVariants;
    public AudioClip[] tailClips;
    [Range(0f, 1f)] public float tailVolume = 0.55f;
    [Min(0f)] public float tailDelay = 0.12f;
    public AudioClip[] reloadSequenceClips;
}
