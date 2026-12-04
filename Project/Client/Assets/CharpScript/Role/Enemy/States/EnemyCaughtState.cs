internal sealed class EnemyCaughtState : IState
{
    private readonly ChasingEnemy _enemy;

    public EnemyCaughtState(ChasingEnemy enemy) => _enemy = enemy;

    public void OnEnter() => _enemy.FinishCatch();
    public void OnUpdate() { }
    public void OnExit() { }
}
