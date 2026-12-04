using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

[AddComponentMenu("UI/Extensions/Virtual List")]
[DisallowMultipleComponent]
[DefaultExecutionOrder(100)]
public sealed class VirtualList : ScrollRect
{
    [SerializeField, HideInInspector, FormerlySerializedAs("_scrollRect")]
    private ScrollRect _legacyScrollRect;
    [SerializeField, Min(1f)] private float _rowHeight = 80f;
    [SerializeField, Min(0f)] private float _spacing;
    [SerializeField] private RectOffset _padding = new RectOffset();
    [SerializeField, Min(0)] private int _bufferRows = 2;

    private Dictionary<int, Row> _rows = new Dictionary<int, Row>();
    private string _itemKey;
    private Func<int, string> _selectItemKey;
    private Func<RectTransform, int, float> _measureHeight;
    private readonly List<float> _heights = new List<float>();
    private float[] _offsets = Array.Empty<float>();
    private int _dirtyOffset = int.MaxValue;
    private Action<RectTransform, int> _bind;
    private Action<RectTransform, int> _unbind;
    private int _count;
    private int _first;
    private int _end;
    private int _truncateAt = int.MaxValue;
    private float _viewportHeight;
    private float _contentWidth;
    private bool _rebind;
    private bool _scrollToEnd;
    private int _scrollIndex = -1;
    private float _scrollRowOffset;

    private float Stride => _rowHeight + _spacing;

#if UNITY_EDITOR
    protected override void Reset()
    {
        base.Reset();
        horizontal = false;
        vertical = true;
    }
#endif

    private readonly struct Row
    {
        public readonly RectTransform View;
        public readonly IPool Lease;
        public readonly string Key;

        public Row(RectTransform view, IPool lease, string key)
        {
            View = view;
            Lease = lease;
            Key = key;
        }
    }

    /// <summary>条目资源根节点须有 RectTransform 和 IPool。归还前调用解绑。</summary>
    public void SetData(string itemKey, int count, Action<RectTransform, int> bind, Action<RectTransform, int> unbind = null)
    {
        if(string.IsNullOrWhiteSpace(itemKey)) throw new ArgumentException("请提供条目资源键。", nameof(itemKey));
        SetData(itemKey, null, count, bind, unbind, null);
    }

    /// <summary>按索引选择条目资源。提供测量回调时，条目激活并绑定后按当前宽度测量高度。</summary>
    public void SetData(int count, Func<int, string> selectItemKey, Action<RectTransform, int> bind,
        Action<RectTransform, int> unbind = null, Func<RectTransform, int, float> measureHeight = null)
    {
        if(selectItemKey == null) throw new ArgumentNullException(nameof(selectItemKey));
        SetData(null, selectItemKey, count, bind, unbind, measureHeight);
    }

    private void SetData(string itemKey, Func<int, string> selectItemKey, int count, Action<RectTransform, int> bind,
        Action<RectTransform, int> unbind, Func<RectTransform, int, float> measureHeight)
    {
        if(count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        if(bind == null) throw new ArgumentNullException(nameof(bind));

        MigrateScrollRect();
        horizontal = false;
        vertical = true;
        if(measureHeight != null || _measureHeight != null || _itemKey != itemKey || _selectItemKey != selectItemKey || _bind != bind || _unbind != unbind)
            ReleaseRows();
        ClearScrollTarget();
        _itemKey = itemKey;
        _selectItemKey = selectItemKey;
        _bind = bind;
        _unbind = unbind;
        _measureHeight = measureHeight;
        _heights.Clear();
        _dirtyOffset = 0;
        _contentWidth = content.rect.width;
        StopMovement();
        SetCount(count);
        RefreshVisible();
    }

    /// <summary>更新尾部条目数量，并保留原有索引的绑定和高度。</summary>
    public void SetCount(int count)
    {
        if(count < 0) throw new ArgumentOutOfRangeException(nameof(count));
        if(_bind == null) throw new InvalidOperationException("请先绑定列表数据。");

        if(count < _count) _truncateAt = Mathf.Min(count, _truncateAt);
        _count = count;
        if(_scrollIndex >= count) _scrollIndex = -1;
        if(_measureHeight != null)
        {
            _dirtyOffset = Mathf.Min(_dirtyOffset, Mathf.Min(count, _heights.Count));
            if(_heights.Count > count) _heights.RemoveRange(count, _heights.Count - count);
            while(_heights.Count < count) _heights.Add(_rowHeight);
            RebuildOffsets();
        }

        UpdateContentHeight();
        SetScrollOffset(_scrollToEnd ? float.PositiveInfinity : content.anchoredPosition.y);
    }

    private void UpdateContentHeight()
    {
        float height = _count == 0 ? 0f : RowTop(_count) - _spacing + _padding.bottom;
        content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
    }

    public void RefreshVisible() => _rebind = true;

    public void ClearBinding()
    {
        try { ReleaseRows(); }
        finally
        {
            _count = 0;
            _itemKey = null;
            _selectItemKey = null;
            _measureHeight = null;
            _bind = null;
            _unbind = null;
            ClearScrollTarget();
            _heights.Clear();
            RefreshVisible();
        }
    }

    public void ScrollTo(int index) => ScrollTo(index, 0f);

    public void ScrollTo(int index, float offsetWithinRow)
    {
        if(index < 0 || index >= _count) throw new ArgumentOutOfRangeException(nameof(index));

        StopMovement();
        ClearScrollTarget();
        if(_measureHeight != null)
        {
            _scrollIndex = index;
            _scrollRowOffset = offsetWithinRow;
            SetScrollOffset(RequestedRowOffset());
        }
        else SetScrollOffset(RowTop(index) + offsetWithinRow);
    }

    public void ScrollToEnd()
    {
        StopMovement();
        _scrollIndex = -1;
        _scrollToEnd = _measureHeight != null && _count > 0;
        SetScrollOffset(float.PositiveInfinity);
    }

    public int GetScrollAnchor(out float offsetWithinRow)
    {
        offsetWithinRow = 0f;
        if(_count == 0) return -1;

        float offset = ClampScrollOffset(content.anchoredPosition.y, viewRect.rect.height);
        int index = Mathf.Min(FirstRowEndingAfter(offset), _count - 1);
        offsetWithinRow = offset - RowTop(index);
        return index;
    }

    public override void OnScroll(PointerEventData eventData)
    {
        ClearScrollTarget();
        base.OnScroll(eventData);
    }

    public override void OnBeginDrag(PointerEventData eventData)
    {
        if(eventData.button == PointerEventData.InputButton.Left) ClearScrollTarget();
        base.OnBeginDrag(eventData);
    }

    private void ClearScrollTarget()
    {
        _scrollToEnd = false;
        _scrollIndex = -1;
    }

    private void MigrateScrollRect()
    {
        ScrollRect legacy = _legacyScrollRect;
        if(!Application.isPlaying || legacy == null || legacy == this) return;

        // 旧场景仍保留独立 ScrollRect，运行时接管已有配置。
        if(content == null)
        {
            content = legacy.content;
            viewport = legacy.viewport;
            movementType = legacy.movementType;
            elasticity = legacy.elasticity;
            inertia = legacy.inertia;
            decelerationRate = legacy.decelerationRate;
            scrollSensitivity = legacy.scrollSensitivity;
            horizontalScrollbar = legacy.horizontalScrollbar;
            verticalScrollbar = legacy.verticalScrollbar;
            horizontalScrollbarVisibility = legacy.horizontalScrollbarVisibility;
            verticalScrollbarVisibility = legacy.verticalScrollbarVisibility;
            horizontalScrollbarSpacing = legacy.horizontalScrollbarSpacing;
            verticalScrollbarSpacing = legacy.verticalScrollbarSpacing;
            onValueChanged = legacy.onValueChanged;
        }

        legacy.enabled = false;
        _legacyScrollRect = null;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        RefreshVisible();
    }

    protected override void OnDisable()
    {
        try { ReleaseRows(); }
        finally { base.OnDisable(); }
    }

    protected override void LateUpdate()
    {
        base.LateUpdate();
        if(_bind == null) return;

        float viewportHeight = viewRect.rect.height;
        if(_viewportHeight != viewportHeight)
        {
            _viewportHeight = viewportHeight;
            SetScrollOffset(_scrollToEnd ? float.PositiveInfinity : content.anchoredPosition.y);
        }

        int anchor = -1;
        float anchorOffset = 0f;
        if(_measureHeight != null)
        {
            anchor = GetScrollAnchor(out anchorOffset);
            float width = content.rect.width;
            if(_contentWidth != width)
            {
                _contentWidth = width;
                for(int index = 0; index < _count; index++) _heights[index] = _rowHeight;
                _dirtyOffset = 0;
                ApplyMeasuredHeights(anchor, anchorOffset);
                RefreshVisible();
            }
        }

        int first = 0, end = 0;
        if(_count > 0 && viewportHeight > 0f)
        {
            float offset = ClampScrollOffset(content.anchoredPosition.y, viewportHeight);
            int visibleFirst = _measureHeight == null ? Mathf.FloorToInt((offset - _padding.top) / Stride) : FirstRowEndingAfter(offset);
            first = Mathf.Clamp(visibleFirst - _bufferRows, 0, _count);
            end = Mathf.Clamp(FirstRowStartingAtOrAfter(offset + viewportHeight) + _bufferRows, first, _count);
        }

        if(!_rebind && _truncateAt == int.MaxValue && first == _first && end == _end)
        {
            ClearScrollTarget();
            return;
        }

        try
        {
            Dictionary<int, Row> rows = _rows;
            ApplyRange(first, end);
            if(ReferenceEquals(rows, _rows) && _dirtyOffset != int.MaxValue && _measureHeight != null)
                ApplyMeasuredHeights(anchor, anchorOffset);
        }
        catch
        {
            _rebind = true;
            throw;
        }
    }

    private float RowTop(int index) => _padding.top + (_measureHeight == null ? index * Stride : _offsets[index]);

    private int FirstRowEndingAfter(float offset)
    {
        if(_measureHeight == null) return Mathf.Clamp(Mathf.FloorToInt((offset - _padding.top + _spacing) / Stride), 0, _count);

        int first = 0, end = _count;
        while(first < end)
        {
            int middle = first + (end - first) / 2;
            if(RowTop(middle + 1) - _spacing <= offset) first = middle + 1;
            else end = middle;
        }

        return first;
    }

    private int FirstRowStartingAtOrAfter(float offset)
    {
        if(_measureHeight == null) return Mathf.CeilToInt((offset - _padding.top) / Stride);

        int first = 0, end = _count;
        while(first < end)
        {
            int middle = first + (end - first) / 2;
            if(RowTop(middle) < offset) first = middle + 1;
            else end = middle;
        }

        return first;
    }

    private void RebuildOffsets()
    {
        if(_offsets.Length <= _count) Array.Resize(ref _offsets, Mathf.Max(_count + 1, _offsets.Length * 2));
        for(int index = _dirtyOffset; index < _count; index++)
            _offsets[index + 1] = _offsets[index] + _heights[index] + _spacing;

        _dirtyOffset = int.MaxValue;
    }

    private void ApplyMeasuredHeights(int anchor, float anchorOffset)
    {
        RebuildOffsets();
        UpdateContentHeight();
        foreach(var row in _rows)
        {
            if(row.Key < _count) PositionRow(row.Value.View, row.Key);
        }

        Vector2 before = content.anchoredPosition;
        if(_scrollToEnd) SetScrollOffset(float.PositiveInfinity);
        else if(_scrollIndex >= 0) SetScrollOffset(RequestedRowOffset());
        else if(anchor >= 0 && anchor < _count) SetScrollOffset(RowTop(anchor) + Mathf.Min(anchorOffset, _heights[anchor]));

        // 测量校正不能计入拖动速度，下一次拖动也要沿用校正后的起点。
        Vector2 correction = content.anchoredPosition - before;
        if(correction != Vector2.zero)
        {
            m_ContentStartPosition += correction;
            UpdatePrevData();
        }
    }

    private float RequestedRowOffset() => RowTop(_scrollIndex) + Mathf.Min(_scrollRowOffset, Mathf.Max(0f, _heights[_scrollIndex] - 1f));

    private void PositionRow(RectTransform view, int index)
    {
        view.sizeDelta = new Vector2(-(_padding.left + _padding.right), _measureHeight == null ? _rowHeight : _heights[index]);
        view.anchoredPosition = new Vector2((_padding.left - _padding.right) * 0.5f, -RowTop(index));
    }

    private void SetScrollOffset(float offset)
    {
        Vector2 position = content.anchoredPosition;
        position.y = ClampScrollOffset(offset, viewRect.rect.height);
        content.anchoredPosition = position;
    }

    private float ClampScrollOffset(float offset, float viewportHeight)
    {
        float maxOffset = Mathf.Max(0f, content.rect.height - viewportHeight);
        return Mathf.Clamp(offset, 0f, maxOffset);
    }

    private void ApplyRange(int first, int end)
    {
        Dictionary<int, Row> rows = _rows;
        var bind = _bind;
        var unbind = _unbind;
        var measure = _measureHeight;
        int truncateAt = _truncateAt;
        _truncateAt = int.MaxValue;
        try
        {
            for(int index = _first; index < _end; index++)
            {
                if(index >= first && index < end && index < truncateAt) continue;
                if(!rows.Remove(index, out Row row)) continue;
                ReturnRow(index, row, unbind);
                if(!ReferenceEquals(rows, _rows)) return;
            }
        }
        catch
        {
            if(ReferenceEquals(rows, _rows)) _truncateAt = Mathf.Min(_truncateAt, truncateAt);
            throw;
        }

        _first = first;
        _end = end;
        bool rebind = _rebind;
        _rebind = false;
        for(int index = first; index < end; index++)
        {
            if(_rebind || index >= _truncateAt || !ReferenceEquals(rows, _rows)) return;
            bool haveRow = rows.TryGetValue(index, out Row row);
            if(haveRow && !rebind) continue;

            string key = _selectItemKey == null ? _itemKey : _selectItemKey(index);
            if(index >= _truncateAt || !ReferenceEquals(rows, _rows)) return;
            if(haveRow)
            {
                if(row.Key == key)
                {
                    BindRow(rows, row, index, bind, measure);
                    continue;
                }

                rows.Remove(index);
                ReturnRow(index, row, unbind);
                if(index >= _truncateAt || !ReferenceEquals(rows, _rows)) return;
            }

            GameObject item = PoolMgr.Instance.RentInactive(key, content);
            row = new Row(item.transform as RectTransform, item.GetComponent<IPool>(), key);
            bool tracked = false;
            try
            {
                if(index < _truncateAt && ReferenceEquals(rows, _rows))
                {
                    RectTransform view = row.View;
                    if(view == null) throw new InvalidOperationException("条目资源根节点必须有 RectTransform。");

                    view.anchorMin = new Vector2(0f, 1f);
                    view.anchorMax = Vector2.one;
                    view.pivot = new Vector2(0.5f, 1f);
                    PositionRow(view, index);
                    rows.Add(index, row);
                    tracked = true;
                    BindRow(rows, row, index, bind, measure);
                }
            }
            catch
            {
                if(tracked && ReferenceEquals(rows, _rows))
                {
                    rows.Remove(index);
                    ReturnRow(index, row, unbind);
                }
                else if(!tracked) PoolMgr.Instance.ReturnIfRented(key, row.Lease);
                throw;
            }

            if(!tracked) PoolMgr.Instance.ReturnIfRented(key, row.Lease);
        }
    }

    private void BindRow(Dictionary<int, Row> rows, Row row, int index, Action<RectTransform, int> bind, Func<RectTransform, int, float> measure)
    {
        if(index >= _truncateAt || !ReferenceEquals(rows, _rows)) return;

        GameObject item = row.View.gameObject;
        if(measure != null && !item.activeSelf) item.SetActive(true);
        if(!ReferenceEquals(rows, _rows) || index >= _truncateAt) return;

        bind(row.View, index);
        if(!ReferenceEquals(rows, _rows) || index >= _truncateAt) return;
        if(measure == null)
        {
            if(!item.activeSelf) item.SetActive(true);
            return;
        }

        float height = measure(row.View, index);
        if(!ReferenceEquals(rows, _rows) || index >= _truncateAt) return;
        if(!(height > 0f) || float.IsInfinity(height)) throw new InvalidOperationException("条目测量高度必须是正的有限值。");
        if(Mathf.Approximately(height, _heights[index])) return;

        _heights[index] = height;
        _dirtyOffset = Mathf.Min(_dirtyOffset, index);
    }

    private void ReleaseRows()
    {
        _first = _end = 0;
        _truncateAt = int.MaxValue;
        Dictionary<int, Row> rows = _rows;
        _rows = new Dictionary<int, Row>();
        if(rows.Count == 0) return;

        ReturnRows(rows, _unbind, deferReturn: !content.gameObject.activeInHierarchy);
    }

    private static async void ReturnAfterDisable(Dictionary<int, Row> rows)
    {
        // Unity 正在停用父级时不能把条目重设父节点。
        await Task.Yield();
        ReturnRows(rows, null, deferReturn: false);
    }

    private static void ReturnRows(Dictionary<int, Row> rows, Action<RectTransform, int> unbind, bool deferReturn)
    {
        List<Exception> errors = null;
        try
        {
            foreach(var row in rows)
            {
                try
                {
                    if(deferReturn)
                    {
                        if(row.Value.View != null) unbind?.Invoke(row.Value.View, row.Key);
                    }
                    else ReturnRow(row.Key, row.Value, unbind);
                }
                catch(Exception error) { (errors ??= new List<Exception>()).Add(error); }
            }
        }
        finally
        {
            if(deferReturn) ReturnAfterDisable(rows);
        }

        if(errors != null) throw new AggregateException(errors);
    }

    private static void ReturnRow(int index, Row row, Action<RectTransform, int> unbind)
    {
        try
        {
            if(row.View != null) unbind?.Invoke(row.View, index);
        }
        finally
        {
            PoolMgr.Instance.ReturnIfRented(row.Key, row.Lease);
        }
    }
}
