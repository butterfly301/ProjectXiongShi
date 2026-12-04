internal sealed class RunningStudentRunState : IState
{
    private readonly RunningStudentObstacle _student;

    public RunningStudentRunState(RunningStudentObstacle student) => _student = student;

    public void OnEnter() => _student.Play(NpcMotion.Run);
    public void OnUpdate() { }
    public void OnExit() { }
}
