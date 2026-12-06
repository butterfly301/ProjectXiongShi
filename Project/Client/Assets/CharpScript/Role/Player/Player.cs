using System;
using DG.Tweening;
using UnityEngine;

public class Player : MonoBehaviour, IHurt
{
    // 掀车抬臂的起落时长，抬得比落得快。
    private const float ThrowRiseSeconds = 0.16f;
    private const float ThrowFallSeconds = 0.26f;

    [SerializeField] private CharacterController _controller;
    [SerializeField] private RunnerEffects _effects;

    [SerializeField] private AnimExpand _animation;
    [SerializeField, Tooltip("跟随角色动作的头部骨骼。")] private Transform _head;
    [SerializeField, Tooltip("相对头部骨骼的头顶接触点坐标。")] private Vector3 _headOffset;
    [SerializeField] private PlayerMoveConfig _moveConfig = new()
    {
        Speed = 5f,
        Acceleration = 10f,
        Deceleration = 15f,
        Gravity = 9.81f
    };
    [SerializeField] private string _moveLeftActionName = "Player/MoveLeft";
    [SerializeField] private string _moveRightActionName = "Player/MoveRight";
    [SerializeField] private float _hurtDuration = 1.3f;
    [SerializeField] private AudioSource _sfxSource;
    [SerializeField] private AudioClip _whooshClip;

    private PlayerMove _move;
    private StateMechine _mechine;
    private PlayerInput _input;
    private bool _initialized;
    private bool _inputRegistered;
    private bool _held;
    private Transform _throwUpperArm;
    private Transform _throwLowerArm;
    private Sequence _throwSwing;
    private float _throwPhase;

    internal event Action<float> DistanceChanged;

    public bool IsInitialized => _initialized;
    public RunnerEffects Effects => _effects;
    public bool IsPaused => _effects.IsMovementLocked;
    public bool IsStunned => _effects.IsStunned;
    public float SpeedMultiplier => _effects.SpeedMultiplier;
    public IPlayerMovementPath MovementPath => _move != null ? _move.MovementPath : null;
    public float ForwardSpeedLimit => Mathf.Abs(_moveConfig.Speed);
    public float SpeedCeiling => Mathf.Abs(_moveConfig.Speed) * PlayerMove.MaxSpeedScale;
    internal float ForwardSpeed => IsPaused ? 0f : Mathf.Max(0f, Vector3.Dot(_controller.velocity, transform.forward));
    public float LaneChangeSpeed => Mathf.Abs(_moveConfig.Speed);
    public float CollisionRadius => _controller.radius * Mathf.Max(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.z));
    public Vector3 HeadPosition => _head.TransformPoint(_headOffset);
    public float DistanceMeters => _move.DistanceMeters;

    public void Init(IPlayerMovementPath movementPath = null)
    {
        if(_initialized)
            throw new InvalidOperationException("Player 已启动。");

        _input = new PlayerInput(InputMgr.Instance, _moveLeftActionName, _moveRightActionName);
        _move = new PlayerMove(_controller, _moveConfig, movementPath);
        _animation.Anim.applyRootMotion = false;
        _animation.Anim.keepAnimatorStateOnDisable = true;
        _mechine = new StateMechine();
        _mechine.AddState(new PlayerMoveState(_move, _input, _controller, _moveConfig));
        _mechine.AddState(new PlayerHurtState(_mechine, _move, _controller, _hurtDuration));
        _mechine.Init<PlayerMoveState>();

        if(isActiveAndEnabled)
            RegisterInput();

        _initialized = true;
        _effects.enabled = isActiveAndEnabled;
    }

    public void Hurt()
    {
        // TODO: 接入角色生命值模块后，在此处理扣血。
        _mechine.ChangeState<PlayerHurtState>();
    }

    internal void Hold() => _held = true;

    internal void Release() => _held = false;

    // 掀车时把右臂抬到前上方再落回，跑步动画照常跑，落回后不再覆盖骨骼。
    public void PlayThrowSwing()
    {
        if(_throwUpperArm == null)
        {
            _throwUpperArm = _animation.Anim.GetBoneTransform(HumanBodyBones.RightUpperArm);
            _throwLowerArm = _animation.Anim.GetBoneTransform(HumanBodyBones.RightLowerArm);
        }

        _throwSwing?.Kill();
        _throwSwing = DOTween.Sequence()
            .Append(DOTween.To(() => _throwPhase, value => _throwPhase = value, 1f, ThrowRiseSeconds).SetEase(Ease.OutQuad))
            .Append(DOTween.To(() => _throwPhase, value => _throwPhase = value, 0f, ThrowFallSeconds).SetEase(Ease.InQuad));
    }

    private void LateUpdate()
    {
        if(_throwPhase <= 0f) return;

        Vector3 direction = _throwLowerArm.position - _throwUpperArm.position;
        Vector3 goal = (transform.forward * 0.7f + Vector3.up * 0.9f).normalized;
        Quaternion delta = Quaternion.FromToRotation(direction, goal);
        _throwUpperArm.rotation = Quaternion.Slerp(_throwUpperArm.rotation, delta * _throwUpperArm.rotation, _throwPhase);
    }

    public bool TryPredictMovement(float seconds, out MovementPathPosition position, out Vector3 ground, out Vector3 forward)
    {
        position = default; ground = default; forward = default;
        if(!_initialized || !isActiveAndEnabled) return false;
        var hurt = _mechine.CurrentState as PlayerHurtState;
        return _move.TryPredict(seconds, _effects, hurt != null ? hurt.RemainingTime : -1f, out position, out ground, out forward);
    }

    // InputMgr 首次访问时完成初始化，外部需在 Player 停用后销毁输入管理器。
    private void OnEnable()
    {
        if(_initialized)
        {
            _effects.enabled = true;
            RegisterInput();
            UpdateAnimation();
        }
    }

    private void RegisterInput()
    {
        _inputRegistered = true;
        _input.Enable();
    }

    private void Update()
    {
        if(!_initialized)
            return;

        if(_held)
        {
            _move.Hold();
            _input.ClearFrameInput();
            UpdateAnimation();
            return;
        }

        float previousDistance = _move.DistanceMeters;
        _move.SpeedMultiplier = SpeedMultiplier;
        _input.PollPointer();
        if(_input.LaneChange != 0) _sfxSource.PlayOneShot(_whooshClip);
        if(IsPaused)
            _move.Hold();
        else
            _mechine.Update();
        _input.ClearFrameInput();

        UpdateAnimation();
        float distance = _move.DistanceMeters;
        if(distance != previousDistance) DistanceChanged?.Invoke(distance);
    }

    private void UpdateAnimation()
    {
        // TODO: 动画模块提供道歉动作和眩晕表现后，在这里接入。
        // State 走跑混合，Vert 与 Hor 决定方向。
        Vector3 velocity = _controller.velocity;
        float forward = Vector3.Dot(velocity, transform.forward) / _moveConfig.Speed;
        float lateral = Vector3.Dot(velocity, transform.right) / _moveConfig.Speed;
        _animation.SetFloat("State", Mathf.Clamp01(forward));
        _animation.SetFloat("Vert", Mathf.Clamp(forward, -1f, 1f));
        _animation.SetFloat("Hor", Mathf.Clamp(lateral, -1f, 1f));
        _animation.SetBool("Running", !_held);
    }

    private void OnDisable()
    {
        _effects.enabled = false;
        if(!_inputRegistered)
            return;

        _inputRegistered = false;

        _input.Disable();
    }
}
