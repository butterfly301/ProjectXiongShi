using System;
using UnityEngine;

public abstract class NpcObstacle : Obstacle
{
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

    protected override void OnInitialized()
    {
        foreach(ModelSlot slot in _modelSlots)
            slot.Select();
    }

    protected override void OnPoolReset()
    {
        foreach(ModelSlot slot in _modelSlots)
            slot.Hide();
    }

    protected void PositionModelSlot(int index, Vector3 localPosition) => _modelSlots[index].Anchor.localPosition = localPosition;

    protected internal void Play(NpcMotion motion)
    {
        foreach(ModelSlot slot in _modelSlots)
            slot.Play(motion);
    }
}
