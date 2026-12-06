using System;
using DG.Tweening;
using UnityEngine;

public abstract class NpcObstacle : Obstacle, IThrowable
{
    // 抛飞参数写在声明处，不读配置表。
    private const float FlyOutDistance = 6f;
    private const float FlyOutHeight = 2.6f;
    private const float FlyDuration = 0.8f;
    private const float RecycleDelay = 0.35f;

    [Serializable]
    private sealed class ModelSlot
    {
        [SerializeField] private Transform _anchor;
        [SerializeField] private AnimExpand[] _models;

        private AnimExpand _selected;

        public Transform Anchor => _anchor;

        public void Select()
        {
            _selected = _models[UnityEngine.Random.Range(0, _models.Length)];
            foreach(AnimExpand model in _models)
                model.gameObject.SetActive(model == _selected);
        }

        public void Hide()
        {
            foreach(AnimExpand model in _models)
                model.gameObject.SetActive(false);

            _selected = null;
        }

        public void Play(NpcMotion motion) => _selected.SetInteger(nameof(NpcMotion), (int)motion);
    }

    [SerializeField] private ModelSlot[] _modelSlots;

    private bool _thrown;
    private Sequence _flight;

    public bool Thrown => _thrown;
    public bool ThrowCostsHealth => true;

    protected override void OnInitialized()
    {
        foreach(ModelSlot slot in _modelSlots)
            slot.Select();
    }

    protected override void OnPoolReset()
    {
        _thrown = false;
        _flight?.Kill();
        _flight = null;
        transform.DOKill();
        _body.detectCollisions = true;
        _body.interpolation = RigidbodyInterpolation.Interpolate;

        foreach(ModelSlot slot in _modelSlots)
            slot.Hide();
    }

    // 把整个 NPC 沿跑道外侧斜上方抛出，落地后延时回收。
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

    protected void PositionModelSlot(int index, Vector3 localPosition) => _modelSlots[index].Anchor.localPosition = localPosition;

    protected internal void Play(NpcMotion motion)
    {
        foreach(ModelSlot slot in _modelSlots)
            slot.Play(motion);
    }
}
