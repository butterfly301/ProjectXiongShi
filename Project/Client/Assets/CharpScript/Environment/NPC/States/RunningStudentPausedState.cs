internal sealed class RunningStudentPausedState : IState
{
    private readonly RunningStudentObstacle _student;
    private readonly StateMechine _states;

    public RunningStudentPausedState(RunningStudentObstacle student, StateMechine states)
    {
        _student = student;
        _states = states;
    }

    // TODO: 动画模块提供道歉动作后，在这里替换待机表现。
    public void OnEnter() => _student.Play(NpcMotion.Idle);

    public void OnUpdate()
    {
        if(_student.HasPauseElapsed) _states.ChangeState<RunningStudentRunState>();
    }

    public void OnExit() { }
}
