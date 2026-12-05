using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerInput
{
    // 单次滑动越过屏宽的多少比例才算换道，避免点击与抖动被当成滑动。
    private const float SwipeWidthFraction = 0.08f;

    private readonly InputMgr _input;
    private readonly string _moveLeftActionName;
    private readonly string _moveRightActionName;
    private readonly string _jumpForwardActionName;
    private bool _dragging;
    private float _dragStartX;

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

    // 按下到抬起之间横向位移超过阈值，按方向换一道。鼠标与触屏都走 Pointer。
    public void PollPointer()
    {
        Pointer pointer = Pointer.current;
        if(pointer == null)
            return;

        if(pointer.press.wasPressedThisFrame)
        {
            _dragging = true;
            _dragStartX = pointer.position.ReadValue().x;
            return;
        }

        if(!_dragging || !pointer.press.wasReleasedThisFrame)
            return;

        _dragging = false;
        float swipe = pointer.position.ReadValue().x - _dragStartX;
        if(Mathf.Abs(swipe) < Screen.width * SwipeWidthFraction)
            return;

        LaneChange += swipe > 0f ? 1 : -1;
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
