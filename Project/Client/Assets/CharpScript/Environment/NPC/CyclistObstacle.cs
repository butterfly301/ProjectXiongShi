using DG.Tweening;
using UnityEngine;

[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public sealed class CyclistObstacle : Obstacle, IThrowable
{
    // 抛飞参数写在声明处，不读配置表。
    private const float FlyOutDistance = 6f;
    private const float FlyOutHeight = 2.6f;
    private const float FlyDuration = 0.8f;
    private const float RecycleDelay = 0.35f;

    [SerializeField, Min(0f), InspectorName("骑行速度（米/秒）")] private float _speed = 2.5f;
    [SerializeField, Min(0f), InspectorName("追尾眩晕时长（秒）")] private float _stunDuration = 0.8f;

    private bool _thrown;
    private Sequence _flight;

    public bool Thrown => _thrown;
    public bool ThrowCostsHealth => false;
    public override float CurrentSpeed => _thrown ? 0f : _speed;
    protected override bool ConsumeTriggerOnHit => false;

    public override ObstacleSpawnShape GetSpawnShape(TrackPath track)
    {
        ObstacleSpawnShape shape = base.GetSpawnShape(track);
        return new ObstacleSpawnShape(1, shape.CenterOffset, shape.HalfWidth, shape.HalfLength, _thrown ? 0f : _speed);
    }

    protected override void OnInitialized()
    {
        if(!NonNegativeFinite(_speed) || !NonNegativeFinite(_stunDuration)) throw new System.InvalidOperationException("请配置有效的骑行速度与追尾眩晕时长。");
        _thrown = false;
        base.OnInitialized();
    }

    protected override void Step(float deltaTime)
    {
        if(_thrown) return;
        MoveAlongTrack(_speed, deltaTime);
    }

    protected override void OnRunnerContact(RunnerEffects runner) => runner.StunFor(_stunDuration);

    // 把人与车当作整体沿跑道外侧斜上方抛出，落地后延时回收。
    public void Throw(TrackPath track)
    {
        _thrown = true;
        _trigger.enabled = false;
        _body.detectCollisions = false;
        _body.interpolation = RigidbodyInterpolation.None;

        track.Evaluate(_pathPosition.Distance, _pathPosition.Offset, out _, out Vector3 forward);
        Vector3 outward = Vector3.Cross(Vector3.up, forward).normalized * (_pathPosition.Offset >= 0f ? 1f : -1f);
        Vector3 destination = transform.position + outward * FlyOutDistance + Vector3.up * FlyOutHeight;

        _flight = DOTween.Sequence()
            .Join(transform.DOJump(destination, FlyOutHeight, 1, FlyDuration))
            .Join(transform.DORotate(new Vector3(0f, 0f, 720f), FlyDuration, RotateMode.FastBeyond360))
            .AppendInterval(RecycleDelay)
            .OnComplete(Recycle);
    }

    protected override void OnPoolReset()
    {
        _thrown = false;
        _flight?.Kill();
        _flight = null;
        transform.DOKill();
        _body.detectCollisions = true;
        _body.interpolation = RigidbodyInterpolation.Interpolate;
        base.OnPoolReset();
    }
}
