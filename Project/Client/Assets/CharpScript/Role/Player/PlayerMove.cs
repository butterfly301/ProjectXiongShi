using System;
using UnityEngine;

[Serializable]
public struct PlayerMoveConfig
{
    public const float GroundedVelocity = -2f;

    // 前进速度上限。
    public float Speed;
    public float Acceleration;
    public float Deceleration;

    // 起跳时的垂直速度。
    public float JumpForce;

    // 重力加速度，使用正值。
    public float Gravity;
}

public class PlayerMove
{
    // 难度曲线：跑满这些米数达到上限，之后维持。
    public const float MaxSpeedScale = 1.35f;

    private readonly CharacterController _controller;
    private readonly PlayerMoveConfig _config;
    private readonly IPlayerMovementPath _movementPath;
    private const float StraightLaneWidth = 1.22f;
    private const float SpeedRampMeters = 600f;

    private Vector3 _velocity;
    private int _targetLane;
    private float _lateralOffset;
    private MovementPathPosition _pathPosition;
    private float _groundHeightOffset;

    public Vector3 Velocity => _velocity;
    public int TargetLane => _targetLane;
    public IPlayerMovementPath MovementPath => _movementPath;
    public float SpeedMultiplier { get; set; } = 1f;
    public float DistanceMeters { get; private set; }
    private float SpeedScale => Mathf.Lerp(1f, MaxSpeedScale, Mathf.Clamp01(DistanceMeters / SpeedRampMeters));

    public PlayerMove(CharacterController controller, PlayerMoveConfig config, IPlayerMovementPath movementPath = null)
    {
        _controller = controller;
        _config = config;
        _movementPath = movementPath;
        _groundHeightOffset = (controller.height * 0.5f - controller.center.y + controller.skinWidth + 0.01f) * controller.transform.lossyScale.y;
        _targetLane = movementPath != null ? movementPath.GetLane(controller.transform.position) : 0;
        if(movementPath != null)
            _pathPosition = movementPath.Project(controller.transform.position);
    }

    public void ChangeLane(int direction)
    {
        if(direction == 0)
            return;

        if(_movementPath != null)
            _targetLane = Mathf.Clamp(_targetLane + direction, 0, _movementPath.LaneCount - 1);
        else
        {
            // TODO: 直线路段提供可用跑道范围后，在此限制换道边界。
            _targetLane += direction;
        }
    }

    public void Move(float verticalVelocity)
    {
        Move(verticalVelocity, _velocity.z * SpeedMultiplier, Mathf.Abs(_config.Speed) * Time.deltaTime);
    }

    public float GetNextVerticalVelocity()
    {
        float verticalVelocity = _velocity.y;
        if((_controller.collisionFlags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            verticalVelocity = 0f;

        bool grounded = _controller.isGrounded && verticalVelocity <= 0f;
        return grounded ? PlayerMoveConfig.GroundedVelocity : verticalVelocity - _config.Gravity * Time.deltaTime;
    }

    public void Hold()
    {
        Move(GetNextVerticalVelocity(), 0f, 0f);
    }

    private void Move(float verticalVelocity, float forwardSpeed, float laneChangeDistance)
    {
        _velocity.y = verticalVelocity;
        float deltaTime = Time.deltaTime;
        Transform target = _controller.transform;
        Vector3 position = target.position;
        Vector3 displacement;
        float pathGroundY = 0f;

        if(_movementPath != null)
        {
            _movementPath.EvaluateMove(_pathPosition, forwardSpeed * deltaTime, _targetLane, laneChangeDistance, out _pathPosition, out Vector3 destination, out Vector3 forward);
            displacement = destination - position;
            pathGroundY = destination.y;
            target.rotation = Quaternion.LookRotation(forward, Vector3.up);
        }
        else
        {
            float nextOffset = Mathf.MoveTowards(_lateralOffset, _targetLane * StraightLaneWidth, laneChangeDistance);
            displacement = target.forward * (forwardSpeed * deltaTime) + target.right * (nextOffset - _lateralOffset);
        }

        displacement.y = verticalVelocity * deltaTime;
        _controller.Move(displacement);
        if(forwardSpeed > 0f)
        {
            Vector3 actualDisplacement = target.position - position;
            actualDisplacement.y = 0f;
            DistanceMeters += Mathf.Clamp(Vector3.Dot(actualDisplacement, target.forward), 0f, forwardSpeed * deltaTime);
        }

        if(_movementPath != null && _controller.isGrounded && verticalVelocity <= 0f) _groundHeightOffset = target.position.y - pathGroundY;

        if(_movementPath != null)
            _pathPosition = _movementPath.Project(target.position, _pathPosition.Distance, Mathf.Abs(forwardSpeed * deltaTime) + laneChangeDistance + 1f);
        else
            _lateralOffset += Vector3.Dot(target.position - position, target.right);
    }

    public void Run(float verticalVelocity)
    {
        _velocity.z = NextForwardSpeed(_velocity.z, false, Time.deltaTime);
        Move(verticalVelocity);
    }

    public void Stop(float verticalVelocity)
    {
        _velocity.z = NextForwardSpeed(_velocity.z, true, Time.deltaTime);
        Move(verticalVelocity);
    }

    public void Jump()
    {
        _velocity.z = _config.Speed * SpeedScale;
        Move(_config.JumpForce);
    }

    private float NextForwardSpeed(float speed, bool stopping, float deltaTime)
    {
        return Mathf.MoveTowards(speed, stopping ? 0f : _config.Speed * SpeedScale, (stopping ? _config.Deceleration : _config.Acceleration) * deltaTime);
    }

    public bool TryPredict(float seconds, RunnerEffects effects, bool jumping, float hurtRemaining, out MovementPathPosition position, out Vector3 ground, out Vector3 forward)
    {
        position = _pathPosition; ground = default; forward = default;
        if(_movementPath == null || !(seconds >= 0f && seconds <= 10f)) return false;
        float speed = _velocity.z, vertical = _velocity.y, height = _controller.transform.position.y;
        bool grounded = _controller.isGrounded && vertical <= 0f;
        if((_controller.collisionFlags & CollisionFlags.Above) != 0 && vertical > 0f) vertical = 0f;
        float elapsed = 0f, now = Time.time, lockUntil = effects.MovementLockUntil;

        while(elapsed < seconds)
        {
            float step = Mathf.Min(1f / 120f, seconds - elapsed);
            float time = now + elapsed + step;
            bool locked = time < lockUntil;
            if(locked)
                vertical = grounded ? PlayerMoveConfig.GroundedVelocity : vertical - _config.Gravity * step;
            else if(hurtRemaining >= 0f)
            {
                hurtRemaining -= step;
                bool recover = hurtRemaining <= 0f && grounded;
                if(recover) hurtRemaining = -1f;
                speed = NextForwardSpeed(speed, !recover, step);
                vertical = grounded ? PlayerMoveConfig.GroundedVelocity : vertical - _config.Gravity * step;
            }
            else if(jumping && !(grounded && vertical <= 0f))
                vertical -= _config.Gravity * step;
            else
            {
                jumping = false;
                speed = NextForwardSpeed(speed, false, step);
                vertical = grounded ? PlayerMoveConfig.GroundedVelocity : vertical - _config.Gravity * step;
            }

            _movementPath.EvaluateMove(position, locked ? 0f : speed * effects.SpeedMultiplierAt(time) * step, _targetLane, locked ? 0f : Mathf.Abs(_config.Speed) * step, out position, out ground, out forward);
            height += vertical * step;
            float floor = ground.y + _groundHeightOffset;
            grounded = height <= floor && vertical <= 0f;
            if(grounded) height = floor;
            elapsed += step;
        }
        _movementPath.EvaluateMove(position, 0f, _targetLane, 0f, out position, out ground, out forward);
        return true;
    }
}
