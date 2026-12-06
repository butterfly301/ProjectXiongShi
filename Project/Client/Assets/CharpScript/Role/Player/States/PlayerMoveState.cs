using UnityEngine;

public class PlayerMoveState : IState
{
    private readonly PlayerMove _move;
    private readonly PlayerInput _input;
    private readonly CharacterController _controller;
    private readonly PlayerMoveConfig _config;

    public PlayerMoveState(PlayerMove move, PlayerInput input, CharacterController controller, PlayerMoveConfig config)
    {
        _move = move;
        _input = input;
        _controller = controller;
        _config = config;
    }

    public void OnEnter()
    {
        Move(_controller.isGrounded);
    }

    public void OnUpdate()
    {
        bool grounded = _controller.isGrounded;
        _move.ChangeLane(_input.LaneChange);

        Move(grounded);
    }

    public void OnExit()
    {
    }

    private void Move(bool grounded)
    {
        float verticalVelocity = grounded ? PlayerMoveConfig.GroundedVelocity : _move.Velocity.y - _config.Gravity * Time.deltaTime;

        _move.Run(verticalVelocity);
    }
}
