using UnityEngine.InputSystem;

public class PlayerInput
{
    private readonly InputMgr _input;
    private readonly string _moveLeftActionName;
    private readonly string _moveRightActionName;
    private readonly string _jumpForwardActionName;

    public int LaneChange { get; private set; }
    public bool JumpRequested { get; private set; }

    public PlayerInput(InputMgr input, string moveLeftActionName, string moveRightActionName, string jumpForwardActionName)
    {
        _input = input;
        _moveLeftActionName = moveLeftActionName;
        _moveRightActionName = moveRightActionName;
        _jumpForwardActionName = jumpForwardActionName;
    }

    public void Enable()
    {
        _input.Register(_moveLeftActionName, OnMoveLeft);
        _input.Register(_moveRightActionName, OnMoveRight);
        _input.Register(_jumpForwardActionName, OnJumpForward);
    }

    public void Disable()
    {
        _input.Unregister(_moveLeftActionName, OnMoveLeft);
        _input.Unregister(_moveRightActionName, OnMoveRight);
        _input.Unregister(_jumpForwardActionName, OnJumpForward);
        ClearFrameInput();
    }

    public void ClearFrameInput()
    {
        LaneChange = 0;
        JumpRequested = false;
    }

    private void OnMoveLeft(InputAction.CallbackContext context)
    {
        LaneChange--;
    }

    private void OnMoveRight(InputAction.CallbackContext context)
    {
        LaneChange++;
    }

    private void OnJumpForward(InputAction.CallbackContext context)
    {
        JumpRequested = true;
    }
}
