using UnityEngine;

public class PlayerHurtState : IState
{
    private readonly StateMechine _mechine;
    private readonly PlayerMove _move;
    private readonly CharacterController _controller;
    private readonly float _duration;
    private float _remainingTime;

    public float RemainingTime => Mathf.Max(0f, _remainingTime);

    public PlayerHurtState(StateMechine mechine, PlayerMove move, CharacterController controller, float duration)
    {
        _mechine = mechine;
        _move = move;
        _controller = controller;
        _duration = duration;
    }

    public void OnEnter()
    {
        // TODO: 角色动画模块提供受击动作后，在此接入。
        _remainingTime = _duration;
    }

    public void OnUpdate()
    {
        _remainingTime -= Time.deltaTime;
        float verticalVelocity = _move.Velocity.y;
        bool grounded = _controller.isGrounded && verticalVelocity <= 0f;

        if(_remainingTime <= 0f && grounded)
        {
            _mechine.ChangeState<PlayerMoveState>();

            return;
        }

        _move.Stop(_move.GetNextVerticalVelocity());
    }

    public void OnExit()
    {
    }
}
