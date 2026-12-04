using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class NormalStudentSpawner
{
    private const float PickupZoneRadius = 3f;
    private const float RecycleBehind = 8f;
    private const int PlacementAttempts = 6;

    [SerializeField, InspectorName("同学模板")] private NormalStudent _template;
    [SerializeField, InspectorName("玩家相机")] private Camera _viewCamera;
    [SerializeField, InspectorName("同时存在上限"), Min(1)] private int _maxAlive = 4;
    [SerializeField, InspectorName("刷新间隔（秒）"), Min(0.1f)] private float _interval = 3f;
    [SerializeField, InspectorName("错过后离开视野回收延时（秒）"), Min(0f)] private float _outOfViewDelay = 3f;
    [SerializeField, InspectorName("前方生成距离（最小/最大米）")] private Vector2 _ahead = new Vector2(20f, 70f);
    [SerializeField, InspectorName("同学最小间距（米）"), Min(1f)] private float _minSpacing = 10f;
    [SerializeField, InspectorName("模型离地高度（米）")] private float _heightOffset = 1f;

    private readonly List<SpawnedStudent> _students = new List<SpawnedStudent>(4);
    private readonly Plane[] _viewPlanes = new Plane[6];
    private TrackPath _track;
    private Bounds _modelBounds;
    private Matrix4x4 _modelToStudent;
    private float _nextSpawnAt;

    private struct SpawnedStudent
    {
        public readonly NormalStudent Student;
        public readonly float Distance;
        public bool HasBeenSeen;
        public float OutOfViewTime;

        public SpawnedStudent(NormalStudent student, float distance)
        {
            Student = student;
            Distance = distance;
            HasBeenSeen = false;
            OutOfViewTime = 0f;
        }
    }

    public void Init(TrackPath track)
    {
        if(!track.TryEvaluateSpawnPoint(0f, true, out _, out _))
            throw new InvalidOperationException("递手机同学需要闭合跑道的外圈生成点。");
        if(!(_ahead.x > 0f && _ahead.y >= _ahead.x && _ahead.y < track.Length * 0.5f))
            throw new InvalidOperationException("同学生成距离应大于零，且最大值应小于半圈。");

        var model = _template.Model;
        _modelBounds = model.localBounds;
        _modelToStudent = _template.transform.worldToLocalMatrix * model.transform.localToWorldMatrix;
        _nextSpawnAt = Time.time;
        _track = track;
    }

    public void Tick(Player player)
    {
        if(_track == null || !_viewCamera.isActiveAndEnabled) return;

        GeometryUtility.CalculateFrustumPlanes(_viewCamera, _viewPlanes);
        RecycleMissedStudents();

        if(Time.time < _nextSpawnAt) return;
        _nextSpawnAt = Time.time + _interval;
        if(!player.TryPredictMovement(0f, out var position, out _, out _)) return;

        RecyclePassedStudents(position.Distance);
        if(!player.IsPaused && _students.Count < _maxAlive)
            TrySpawn(position.Distance, player.Effects);
    }

    internal bool BlocksObstacle(float distance, float halfLength) => HasStudentNear(distance, PickupZoneRadius + halfLength);

    private void TrySpawn(float playerDistance, RunnerEffects runner)
    {
        for(int i = 0; i < PlacementAttempts; i++)
        {
            float distance = Mathf.Repeat(playerDistance + UnityEngine.Random.Range(_ahead.x, _ahead.y), _track.Length);
            if(HasStudentNear(distance, _minSpacing) || HasObstacleNear(distance, runner)) continue;
            if(!_track.TryEvaluateSpawnPoint(distance, true, out var point, out _)) return;

            _track.Evaluate(distance, 0f, out var center, out _);
            // 模板的领取触发器在本地左侧，旋转后保持它朝向跑道。
            Quaternion rotation = Quaternion.LookRotation(Vector3.Cross(point - center, Vector3.up), Vector3.up);
            point += Vector3.up * _heightOffset;
            if(SpawnIsInView(point, rotation)) continue;

            var student = UnityEngine.Object.Instantiate(_template, point, rotation, _track.transform);
            _students.Add(new SpawnedStudent(student, distance));
            student.gameObject.SetActive(true);
            return;
        }
    }

    private bool SpawnIsInView(Vector3 position, Quaternion rotation)
    {
        Matrix4x4 modelToWorld = Matrix4x4.TRS(position, rotation, _template.transform.localScale) * _modelToStudent;
        Vector3 half = _modelBounds.extents;
        Vector3 x = modelToWorld.MultiplyVector(Vector3.right * half.x);
        Vector3 y = modelToWorld.MultiplyVector(Vector3.up * half.y);
        Vector3 z = modelToWorld.MultiplyVector(Vector3.forward * half.z);
        Vector3 size = new Vector3(
            Mathf.Abs(x.x) + Mathf.Abs(y.x) + Mathf.Abs(z.x),
            Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y),
            Mathf.Abs(x.z) + Mathf.Abs(y.z) + Mathf.Abs(z.z)) * 2f;
        var bounds = new Bounds(modelToWorld.MultiplyPoint3x4(_modelBounds.center), size);
        return GeometryUtility.TestPlanesAABB(_viewPlanes, bounds);
    }

    private bool HasStudentNear(float distance, float clearance)
    {
        foreach(var entry in _students)
            if(Mathf.Abs(_track.GetSignedDistance(distance, entry.Distance)) < clearance) return true;

        return false;
    }

    private bool HasObstacleNear(float distance, RunnerEffects runner)
    {
        var active = Obstacle.Active;
        for(int i = 0; i < active.Count; i++)
        {
            var obstacle = active[i];
            if(obstacle.Track != _track || !obstacle.IsReady || !obstacle.IsThreatTo(runner)) continue;

            float halfLength = obstacle.GetSpawnShape(_track).HalfLength;
            if(Mathf.Abs(_track.GetSignedDistance(distance, obstacle.PathPosition.Distance)) < PickupZoneRadius + halfLength)
                return true;
        }

        return false;
    }

    private void RecycleMissedStudents()
    {
        int cullingMask = _viewCamera.cullingMask;
        for(int i = _students.Count - 1; i >= 0; i--)
        {
            var entry = _students[i];
            if(entry.Student.PhoneTaken) continue;

            var model = entry.Student.Model;
            bool visible = model.enabled && model.gameObject.activeInHierarchy && (cullingMask & (1 << model.gameObject.layer)) != 0
                && GeometryUtility.TestPlanesAABB(_viewPlanes, model.bounds);
            if(visible)
            {
                entry.HasBeenSeen = true;
                entry.OutOfViewTime = 0f;
            }
            else if(entry.HasBeenSeen)
            {
                entry.OutOfViewTime += Time.deltaTime;
                if(entry.OutOfViewTime >= _outOfViewDelay)
                {
                    RecycleStudent(i);
                    continue;
                }
            }

            _students[i] = entry;
        }
    }

    private void RecyclePassedStudents(float playerDistance)
    {
        for(int i = _students.Count - 1; i >= 0; i--)
        {
            var entry = _students[i];
            if(!entry.Student.PhoneTaken || _track.GetSignedDistance(entry.Distance, playerDistance) < RecycleBehind) continue;

            RecycleStudent(i);
        }
    }

    private void RecycleStudent(int index)
    {
        UnityEngine.Object.Destroy(_students[index].Student.gameObject);
        _students.RemoveAt(index);
    }
}
