using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class EnemySpawner
{
    private const string PoolKey = AddressableKeys.ChasingEnemy_Prefab;
    private const float SpawnInterval = 6f;
    private const float MinimumSpacing = 8f;
    private const int PlacementAttempts = 8;
    private static readonly Vector3 SpawnBoundsSize = new Vector3(2f, 3f, 2f);

    private readonly TrackPath _track;
    private readonly Player _player;
    private readonly Camera _camera;
    private readonly int _maxAlive;
    private readonly Action<Player> _onCaught;
    private readonly List<ChasingEnemy> _active;
    private readonly Plane[] _viewPlanes = new Plane[6];
    private ChasingEnemy _template;
    private float _nextSpawnAt;

    public EnemySpawner(TrackPath track, Player player, Camera camera, int maxAlive, Action<Player> onCaught)
    {
        if(maxAlive < 1) throw new ArgumentOutOfRangeException(nameof(maxAlive));
        if(!track.TryGetSidePosition(0f, true, out _))
            throw new InvalidOperationException("保安观察需要跑道外圈点位。");

        _track = track;
        _player = player;
        _camera = camera;
        _maxAlive = maxAlive;
        _onCaught = onCaught;
        _active = new List<ChasingEnemy>(maxAlive);
    }

    public void Start()
    {
        _template = PoolMgr.Instance.Prewarm(PoolKey, _maxAlive).GetComponent<ChasingEnemy>();
        _nextSpawnAt = Time.time + SpawnInterval;
        TrySpawn(true);
    }

    public void Tick()
    {
        if(_active.Count >= _maxAlive || Time.time < _nextSpawnAt) return;

        _nextSpawnAt = Time.time + SpawnInterval;
        TrySpawn(false);
    }

    public void ReleaseAll()
    {
        for(int i = _active.Count - 1; i >= 0; i--)
            PoolMgr.Instance.Return(PoolKey, _active[i].gameObject);
    }

    private void TrySpawn(bool atStart)
    {
        if(!_player.TryPredictMovement(0f, out var playerPosition, out _, out _)) return;

        if(!atStart) GeometryUtility.CalculateFrustumPlanes(_camera, _viewPlanes);
        float near = Mathf.Min(16f, _track.Length * 0.2f);
        float far = Mathf.Min(70f, _track.Length * 0.4f);
        for(int i = 0; i < PlacementAttempts; i++)
        {
            float ahead = i == 0 ? near : UnityEngine.Random.Range(near, far);
            if(!_track.TryGetSidePosition(playerPosition.Distance + ahead, true, out var station))
                throw new InvalidOperationException("保安观察需要跑道外圈点位。");
            if(HasEnemyNear(station.Distance)) continue;

            if(!atStart)
            {
                _track.Evaluate(station.Distance, station.Offset, out var point, out _);
                var bounds = new Bounds(point + Vector3.up * 1.25f, SpawnBoundsSize);
                if(GeometryUtility.TestPlanesAABB(_viewPlanes, bounds)) continue;
                if(_template.IsSightRangeVisible(_track, station, _viewPlanes)) continue;
            }

            if(!PoolMgr.Instance.TryGet(PoolKey, out var root)) return;
            var enemy = root.GetComponent<ChasingEnemy>();
            _active.Add(enemy);
            enemy.Returned += OnReturned;
            enemy.Caught += _onCaught;
            try
            {
                enemy.Init(_track, _player, station, _camera);
            }
            catch
            {
                PoolMgr.Instance.Return(PoolKey, root);
                throw;
            }
            return;
        }
    }

    private bool HasEnemyNear(float distance)
    {
        foreach(var enemy in _active)
            if(Mathf.Abs(_track.GetSignedDistance(distance, enemy.DistanceOnTrack)) < MinimumSpacing) return true;

        return false;
    }

    private void OnReturned(ChasingEnemy enemy)
    {
        _active.Remove(enemy);
        _nextSpawnAt = Mathf.Max(_nextSpawnAt, Time.time + SpawnInterval);
    }
}
