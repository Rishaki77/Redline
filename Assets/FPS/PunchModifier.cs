using UnityEngine;

/// <summary>
/// Attaches to a weapon (or any child of the weapon root) and multiplies FPSWeapon stats
/// at Awake time. The "punch" profile: heavier damage, more bullet spread and a stronger
/// gun-kick, with a slightly calmer camera view kick so the recoil feels punchy, not floaty.
/// </summary>
public class PunchModifier : MonoBehaviour
{
    [Header("Punch Profile (multipliers)")]
    [Tooltip("Damage multiplier.")]
    [Min(1f)] public float damageMulti = 1.4f;

    [Tooltip("Camera pitch kick multiplier (applied to the magnitude of recoilX).")]
    [Min(0f)] public float cameraRecoilMulti = 0.8f;

    [Tooltip("Permanent view-shift multiplier (0 = no permanent drift).")]
    public float permanentKickMulti = 0.6f;

    [Tooltip("Barrel gun-kick translation multiplier.")]
    [Min(0f)] public float weaponKickMulti = 1.4f;

    [Tooltip("Barrel pitch kick multiplier (degrees).")]
    [Min(0f)] public float weaponRotMulti = 1.3f;

    [Tooltip("Per-shot spread bloom multiplier.")]
    [Min(0f)] public float spreadPerShotMulti = 1.6f;
}
