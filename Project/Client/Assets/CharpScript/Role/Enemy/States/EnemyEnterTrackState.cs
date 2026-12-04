internal sealed class EnemyEnterTrackState : IState
{
    private readonly ChasingEnemy _enemy;

    public EnemyEnterTrackState(ChasingEnemy enemy) => _enemy = enemy;

    public void OnEnter() => _enemy.BeginEntry();
    public void OnUpdate() => _enemy.EnterTrack();
    public void OnExit() { }
}
