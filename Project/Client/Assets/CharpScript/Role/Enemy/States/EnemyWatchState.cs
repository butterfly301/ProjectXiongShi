internal sealed class EnemyWatchState : IState
{
    private readonly ChasingEnemy _enemy;

    public EnemyWatchState(ChasingEnemy enemy) => _enemy = enemy;

    public void OnEnter() => _enemy.BeginWatching();
    public void OnUpdate() => _enemy.Watch();
    public void OnExit() { }
}
