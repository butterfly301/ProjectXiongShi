using UnityEngine;

public class FollowCamera : MonoBehaviour
{
    [SerializeField] private Transform _target;
    [SerializeField, Min(0f), Tooltip("沿玩家朝向向后偏移的距离。")] private float _distance = 6f;
    [SerializeField, Tooltip("相对目标的高度。")] private float _height = 3f;
    [SerializeField, Tooltip("俯仰角，正值向下看。")] private float _pitch = 20f;
    [SerializeField, Min(0.01f)] private float _positionSmoothTime = 0.12f;
    [SerializeField, Min(0f)] private float _rotationSharpness = 12f;

    private Vector3 _positionVelocity;

    public void Init(Transform target)
    {
        _target = target;
        _positionVelocity = Vector3.zero;

        if(_target != null)
        {
            GetPose(out Vector3 position, out Quaternion rotation);
            transform.SetPositionAndRotation(position, rotation);
        }
    }

    private void LateUpdate()
    {
        if(_target == null)
            return;

        GetPose(out Vector3 position, out Quaternion rotation);
        position = Vector3.SmoothDamp(transform.position, position, ref _positionVelocity, _positionSmoothTime);
        rotation = Quaternion.Slerp(transform.rotation, rotation, 1f - Mathf.Exp(-_rotationSharpness * Time.deltaTime));
        transform.SetPositionAndRotation(position, rotation);
    }

    private void GetPose(out Vector3 position, out Quaternion rotation)
    {
        Vector3 forward = Vector3.ProjectOnPlane(_target.forward, Vector3.up).normalized;
        position = _target.position - forward * _distance + Vector3.up * _height;
        rotation = Quaternion.LookRotation(forward, Vector3.up) * Quaternion.Euler(_pitch, 0f, 0f);
    }
}
