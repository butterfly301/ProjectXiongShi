internal sealed class EnemyChaseState : IState
{
    private readonly ChasingEnemy _enemy;

    public EnemyChaseState(ChasingEnemy enemy) => _enemy = enemy;

    public void OnEnter() => _enemy.BeginChase();
    public void OnUpdate() => _enemy.Chase();
    public void OnExit() { }
}
