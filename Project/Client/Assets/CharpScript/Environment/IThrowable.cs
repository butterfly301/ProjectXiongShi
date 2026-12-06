// 能被主角掀飞的障碍物。掀骑车同学免费，掀不骑车同学要扣生命值。
public interface IThrowable
{
    bool Thrown { get; }
    bool ThrowCostsHealth { get; }
    void Throw(TrackPath track);
}
