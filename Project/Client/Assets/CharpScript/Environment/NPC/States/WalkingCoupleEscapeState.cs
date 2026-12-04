internal sealed class WalkingCoupleEscapeState : IState
{
    private readonly WalkingCoupleObstacle _couple;

    public WalkingCoupleEscapeState(WalkingCoupleObstacle couple) => _couple = couple;

    public void OnEnter() => _couple.Play(NpcMotion.Run);
    public void OnUpdate() { }
    public void OnExit() { }
}
