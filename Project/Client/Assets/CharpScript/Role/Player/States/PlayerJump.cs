using UnityEngine;

public class PlayerJumpState : IState
{
    private readonly StateMechine _mechine;
    private readonly PlayerMove _move;
    private readonly PlayerInput _input;
    private readonly CharacterController _controller;
    private readonly PlayerMoveConfig _config;

    public PlayerJumpState(StateMechine mechine, PlayerMove move, PlayerInput input, CharacterController controller, PlayerMoveConfig config)
    {
        _mechine = mechine;
        _move = move;
        _input = input;
        _controller = controller;
        _config = config;
    }

    public void OnEnter()
    {
        _move.Jump();
    }

    public void OnUpdate()
    {
        _move.ChangeLane(_input.LaneChange);
        float verticalVelocity = _move.Velocity.y;

        if((_controller.collisionFlags & CollisionFlags.Above) != 0 && verticalVelocity > 0f)
            verticalVelocity = 0f;

        if(_controller.isGrounded && verticalVelocity <= 0f)
        {
            _mechine.ChangeState<PlayerMoveState>();

            return;
        }

        _move.Move(verticalVelocity - _config.Gravity * Time.deltaTime);
    }

    public void OnExit()
    {
    }
}
