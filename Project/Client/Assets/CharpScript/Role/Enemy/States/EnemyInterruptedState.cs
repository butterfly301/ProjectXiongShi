internal sealed class EnemyInterruptedState : IState
{
    private readonly ChasingEnemy _enemy;

    public EnemyInterruptedState(ChasingEnemy enemy) => _enemy = enemy;

    public void OnEnter() => _enemy.InterruptChase();
    public void OnUpdate() { }
    public void OnExit() { }
}
