internal sealed class WalkingCoupleWalkState : IState
{
    private readonly WalkingCoupleObstacle _couple;

    public WalkingCoupleWalkState(WalkingCoupleObstacle couple) => _couple = couple;

    public void OnEnter() => _couple.Play(NpcMotion.Walk);
    public void OnUpdate() { }
    public void OnExit() { }
}
