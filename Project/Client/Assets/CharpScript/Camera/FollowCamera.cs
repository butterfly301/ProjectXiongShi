using DG.Tweening;
using UnityEngine;

public class FollowCamera : MonoBehaviour
{
    [SerializeField] private Transform _target;
    [SerializeField, Min(0f), Tooltip("沿玩家朝向向后偏移的距离。")] private float _distance = 6f;
    [SerializeField, Tooltip("相对目标的高度。")] private float _height = 3f;
    [SerializeField, Tooltip("俯仰角，正值向下看。")] private float _pitch = 20f;
    [SerializeField, Min(0.01f)] private float _positionSmoothTime = 0.12f;
    [SerializeField, Min(0f)] private float _rotationSharpness = 12f;
    [SerializeField, Min(0f), Tooltip("震屏幅度（米）。")] private float _shakeStrength = 0.16f;
    [SerializeField, Min(0f), Tooltip("震屏时长（秒）。")] private float _shakeDuration = 0.22f;

    private Vector3 _positionVelocity;
    private Transform _shakeOrigin;
    private Vector3 _basePosition;
    private Quaternion _baseRotation;

    public void Init(Transform target)
    {
        _target = target;
        _positionVelocity = Vector3.zero;

        if(_target != null)
        {
            GetPose(out _basePosition, out _baseRotation);
            transform.SetPositionAndRotation(_basePosition, _baseRotation);
        }
    }

    // 抖动由独立空物体承载，跟随后再叠加偏移，避免与跟随写位置互相覆盖。
    public void Shake()
    {
        if(_shakeOrigin == null)
        {
            _shakeOrigin = new GameObject("CameraShake").transform;
            _shakeOrigin.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        _shakeOrigin.DOKill();
        _shakeOrigin.position = Vector3.zero;
        _shakeOrigin.DOShakePosition(_shakeDuration, _shakeStrength, 14, 90f, false, true);
    }

    private void LateUpdate()
    {
        if(_target == null)
            return;

        GetPose(out Vector3 position, out Quaternion rotation);
        _basePosition = Vector3.SmoothDamp(_basePosition, position, ref _positionVelocity, _positionSmoothTime);
        _baseRotation = Quaternion.Slerp(_baseRotation, rotation, 1f - Mathf.Exp(-_rotationSharpness * Time.deltaTime));

        Vector3 shake = _shakeOrigin != null ? _shakeOrigin.position : Vector3.zero;
        transform.SetPositionAndRotation(_basePosition + shake, _baseRotation);
    }

    private void GetPose(out Vector3 position, out Quaternion rotation)
    {
        Vector3 forward = Vector3.ProjectOnPlane(_target.forward, Vector3.up).normalized;
        position = _target.position - forward * _distance + Vector3.up * _height;
        rotation = Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Euler(_pitch, 0f, 0f);
    }
}
