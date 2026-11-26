using System;
using UnityEngine;
using UnityEngine.Animations;

/// <summary>
/// 콘텐츠 리그의 목과 머리를 대치 대상 쪽으로 보정하는 연출
/// </summary>
[DisallowMultipleComponent]
public class EnemyConfrontationLook : MonoBehaviour
{
    [Header("----- Animator 기준 본 경로 -----")]
    [SerializeField] string _headBonePath;
    [SerializeField] string _neckBonePath;

    [Header("----- 시선 보정 설정 -----")]
    [SerializeField, Range(0f, 90f)] float _maxYaw = 35f;
    [SerializeField, Range(0f, 45f)] float _maxPitch = 15f;
    [SerializeField, Range(0f, 1f)] float _headWeight = 0.85f;
    [SerializeField, Range(0f, 1f)] float _neckWeight = 0.25f;
    [SerializeField, Min(0.01f)] float _blendTime = 0.15f;

    Transform _facingReference;
    Transform _aimTarget;
    AimConstraint _headConstraint;
    AimConstraint _neckConstraint;
    float _weight;

    void OnDisable()
    {
        ResetPose();
    }

    void ResolveBones(Animator animator, out Transform head, out Transform neck)
    {
        if (animator == null || !animator.transform.IsChildOf(transform))
            throw new MissingReferenceException($"{name}: 같은 Content의 시선 보정 Animator 연결 필요");

        Transform rig = animator.transform;
        head = string.IsNullOrWhiteSpace(_headBonePath) ? null : rig.Find(_headBonePath);
        if (head == null || head == rig)
            throw new MissingReferenceException($"{name}: Animator 기준 머리 본 경로 확인 필요 ({_headBonePath})");

        neck = null;
        if (!string.IsNullOrWhiteSpace(_neckBonePath))
        {
            neck = rig.Find(_neckBonePath);
            if (neck == null || neck == rig || neck == head || !head.IsChildOf(neck))
                throw new MissingReferenceException($"{name}: 머리의 상위 계층인 목 본 경로 확인 필요 ({_neckBonePath})");
        }
    }

    AimConstraint CreateConstraint(Transform bone)
    {
        // 리그별 본 로컬 축의 차이를 반영한 기본 자세 맞춤
        AimConstraint constraint = bone.gameObject.AddComponent<AimConstraint>();
        constraint.aimVector = bone.InverseTransformDirection(_facingReference.forward);
        constraint.upVector = bone.InverseTransformDirection(_facingReference.up);
        constraint.worldUpType = AimConstraint.WorldUpType.ObjectRotationUp;
        constraint.worldUpObject = _facingReference;
        constraint.worldUpVector = Vector3.up;
        constraint.rotationAtRest = bone.localEulerAngles;
        constraint.AddSource(new ConstraintSource { sourceTransform = _aimTarget, weight = 1f });
        constraint.weight = 0f;
        constraint.constraintActive = false;
        constraint.locked = true;
        return constraint;
    }

    float UpdateAimTarget(Vector3 position)
    {
        Vector3 origin = _headConstraint.transform.position;
        Vector3 offset = position - origin;
        if (offset.sqrMagnitude < 0.0001f) return 0f;

        Vector3 local = _facingReference.InverseTransformDirection(offset);
        float horizontal = new Vector2(local.x, local.z).magnitude;
        float rawYaw = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
        float rawPitch = -Mathf.Atan2(local.y, horizontal) * Mathf.Rad2Deg;
        float yaw = Mathf.Clamp(rawYaw, -_maxYaw, _maxYaw);
        float pitch = Mathf.Clamp(rawPitch, -_maxPitch, _maxPitch);

        Vector3 localDirection = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
        Vector3 worldDirection = _facingReference.TransformDirection(localDirection);
        _aimTarget.position = origin + worldDirection * Mathf.Max(1f, offset.magnitude);

        // 대상이 등 뒤를 지날 때 좌우 회전 반전 완화
        return Mathf.InverseLerp(120f, 70f, Mathf.Abs(rawYaw));
    }

    void ApplyWeights()
    {
        SetWeight(_headConstraint, _weight * _headWeight);
        if (_neckConstraint != null)
            SetWeight(_neckConstraint, _weight * _neckWeight);
    }

    static void SetWeight(AimConstraint constraint, float weight)
    {
        constraint.weight = weight;
        bool active = weight > 0f;
        if (constraint.constraintActive != active)
            constraint.constraintActive = active;
    }

    /// <summary>
    /// 프리팹에 정의한 시선 본 경로와 보정 범위 검사
    /// </summary>
    /// <param name="animator">Content의 모델 Animator</param>
    public void ValidateConfiguration(Animator animator)
    {
        ResolveBones(animator, out _, out _);

        if (!(_maxYaw >= 0f && _maxYaw <= 90f) || !(_maxPitch >= 0f && _maxPitch <= 45f) ||
            !(_headWeight >= 0f && _headWeight <= 1f) || !(_neckWeight >= 0f && _neckWeight <= 1f) ||
            !(_blendTime >= 0.01f) || float.IsInfinity(_blendTime))
        {
            throw new InvalidOperationException($"{name}: 유효한 시선 회전 범위, 가중치 및 전환 시간 필요");
        }
    }

    /// <summary>
    /// 지정한 리그에 이번 Content 수명의 시선 보정과 목표 생성
    /// </summary>
    /// <param name="animator">Content의 모델 Animator</param>
    /// <param name="facingReference">전방과 수직 축을 제공할 적 루트</param>
    public void Bind(Animator animator, Transform facingReference)
    {
        if (facingReference == null || !transform.IsChildOf(facingReference) || transform == facingReference)
            throw new MissingReferenceException($"{name}: Content의 상위 적 루트 연결 필요");

        if (_aimTarget != null)
            throw new InvalidOperationException($"{name}: Content당 한 번의 시선 연결 필요");

        ResolveBones(animator, out Transform head, out Transform neck);
        _facingReference = facingReference;
        _aimTarget = new GameObject("Confrontation Aim Target").transform;
        _aimTarget.SetParent(transform, false);
        _aimTarget.position = head.position + facingReference.forward;
        _headConstraint = CreateConstraint(head);
        if (neck != null)
            _neckConstraint = CreateConstraint(neck);
    }

    /// <summary>
    /// 주시 위치와 보정 가중치 갱신
    /// </summary>
    /// <param name="lookPosition">월드 주시 위치 또는 보정 해제 요청</param>
    /// <param name="deltaTime">이번 프레임의 경과 시간</param>
    public void Tick(Vector3? lookPosition, float deltaTime)
    {
        if (!isActiveAndEnabled) return;

        if (_headConstraint == null)
            throw new InvalidOperationException($"{name}: 시선 갱신 전 Bind 필요");

        float targetWeight = lookPosition.HasValue ? UpdateAimTarget(lookPosition.Value) : 0f;
        float weight = Mathf.MoveTowards(_weight, targetWeight, deltaTime / _blendTime);
        if (_weight == weight) return;

        _weight = weight;
        ApplyWeights();
    }

    /// <summary>
    /// 사망 또는 비활성화 시 시선 보정 즉시 해제
    /// </summary>
    public void ResetPose()
    {
        if (_headConstraint == null || _weight == 0f) return;

        _weight = 0f;
        ApplyWeights();
    }
}
