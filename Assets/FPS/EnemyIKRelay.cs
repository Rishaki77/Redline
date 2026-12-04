using UnityEngine;

/// <summary>
/// Attached alongside the humanoid <see cref="Animator"/> on an enemy model (e.g. Y Bot)
/// to drive LookAt IK and aim the weapon hand toward the target without solving arm IK.
/// Automatically added/managed by <see cref="FPSEnemy"/>.
/// </summary>
[RequireComponent(typeof(Animator))]
public class EnemyIKRelay : MonoBehaviour
{
    [Header("IK Weights")]
    [SerializeField] private float lookAtBodyWeight = 0.35f;
    [SerializeField] private float lookAtHeadWeight = 0.85f;
    [SerializeField] private float lookAtEyesWeight = 0.9f;
    [SerializeField] private float lookAtClampWeight = 0.55f;
    [SerializeField] private float ikBlendSpeed = 8f;

    [Header("Weapon Arm IK")]
    [SerializeField, Range(0f, 1f)] private float rightArmIKWeight = 0.35f;
    [SerializeField, Min(0f)] private float rightHandAimReach = 0.35f;

    private Animator _animator;
    private Vector3 _aimTarget;
    private float _targetLookWeight;
    private float _targetHandWeight;
    private float _currentLookWeight;
    private float _currentHandWeight;
    private Transform _rightHand;
    private Transform _weaponHolder;

    private void Awake()
    {
        _animator = GetComponent<Animator>();
        if (_animator != null && _animator.isHuman)
        {
            _rightHand = _animator.GetBoneTransform(HumanBodyBones.RightHand);
            if (_rightHand != null)
                _weaponHolder = _rightHand.Find("WeaponHolder");
        }
    }

    /// <summary>
    /// Updates the desired IK target and blend weights for this frame.
    /// </summary>
    public void SetIKState(Vector3 aimWorldPos, float lookWeight, float handWeight, Transform leftHandGrip = null)
    {
        _aimTarget = aimWorldPos;
        _targetLookWeight = Mathf.Clamp01(lookWeight);
        _targetHandWeight = Mathf.Clamp01(handWeight);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        _currentLookWeight = Mathf.MoveTowards(_currentLookWeight, _targetLookWeight, ikBlendSpeed * dt);
        _currentHandWeight = Mathf.MoveTowards(_currentHandWeight, _targetHandWeight, ikBlendSpeed * dt);
    }

    private void OnAnimatorIK(int layerIndex)
    {
        if (_animator == null || !_animator.isHuman) return;

        // Apply LookAt IK on Base Layer (0)
        if (layerIndex == 0)
        {
            _animator.SetLookAtWeight(_currentLookWeight, lookAtBodyWeight, lookAtHeadWeight, lookAtEyesWeight, lookAtClampWeight);
            if (_currentLookWeight > 0.001f)
            {
                _animator.SetLookAtPosition(_aimTarget);
            }
        }

        // Add a small, clamped reach toward the aim direction. The low IK weight
        // lets the animation keep its elbow pose while the arm follows the target.
        int handLayer = _animator.layerCount > 1 ? 1 : 0;
        if (layerIndex != handLayer) return;

        if (_currentHandWeight <= 0.001f || _rightHand == null)
        {
            _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
            _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
            _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);
            return;
        }

        Vector3 aimDirection = _aimTarget - _rightHand.position;
        if (aimDirection.sqrMagnitude < 0.001f) return;

        Vector3 handTarget = _rightHand.position + aimDirection.normalized * rightHandAimReach;
        _animator.SetIKPositionWeight(AvatarIKGoal.RightHand, _currentHandWeight * rightArmIKWeight);
        _animator.SetIKPosition(AvatarIKGoal.RightHand, handTarget);
        _animator.SetIKRotationWeight(AvatarIKGoal.RightHand, 0f);
        _animator.SetIKHintPositionWeight(AvatarIKHint.RightElbow, 0f);

    }

    private void LateUpdate()
    {
        // Keep the weapon's forward axis on the target after the subtle positional
        // arm IK has adjusted the reach.
        if (_animator == null || !_animator.isHuman || _rightHand == null || _currentHandWeight <= 0.001f)
            return;

        // FPSEnemy may create the holder after this component's Awake runs.
        if (_weaponHolder == null)
            _weaponHolder = _rightHand.Find("WeaponHolder");

        Vector3 aimOrigin = _weaponHolder != null ? _weaponHolder.position : _rightHand.position;
        Vector3 currentAimAxis = _weaponHolder != null ? _weaponHolder.forward : _rightHand.forward;
        Vector3 aimDir = _aimTarget - aimOrigin;
        if (aimDir.sqrMagnitude < 0.001f || currentAimAxis.sqrMagnitude < 0.001f)
            return;

        Quaternion correction = Quaternion.FromToRotation(currentAimAxis, aimDir.normalized);
        Quaternion targetHandRotation = correction * _rightHand.rotation;
        _rightHand.rotation = Quaternion.Slerp(_rightHand.rotation, targetHandRotation, _currentHandWeight);
    }
}
