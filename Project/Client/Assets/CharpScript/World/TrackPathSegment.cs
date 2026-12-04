using UnityEngine.Splines;

public readonly struct TrackPathSegment
{
    public readonly int StartId;
    public readonly int EndId;
    public readonly int NodeCount;
    public readonly BezierCurve Curve;

    public TrackPathSegment(int startId, int endId, int nodeCount, BezierCurve curve)
    {
        StartId = startId;
        EndId = endId;
        NodeCount = nodeCount;
        Curve = curve;
    }
}
