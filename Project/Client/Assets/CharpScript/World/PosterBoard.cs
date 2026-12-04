using UnityEngine;

[DisallowMultipleComponent]
public sealed class PosterBoard : MonoBehaviour
{
    [SerializeField, InspectorName("板面宽度 米"), Min(0.4f)] private float _width = 1.2f;
    [SerializeField, InspectorName("板面高度 米"), Min(0.4f)] private float _height = 1.6f;
    [SerializeField, InspectorName("板底离地 米"), Min(0.2f)] private float _clearance = 0.7f;
    [SerializeField, HideInInspector] private Transform _panel;
    [SerializeField, HideInInspector] private Transform _front;
    [SerializeField, HideInInspector] private Transform _back;
    [SerializeField, HideInInspector] private Transform[] _frame;
    [SerializeField, HideInInspector] private Transform[] _posts;
    [SerializeField, HideInInspector] private Transform[] _feet;

    public void ApplyDimensions()
    {
        const float border = 0.06f;
        float center = _clearance + border + _height * 0.5f;
        SetPart(_panel, new Vector3(0f, center, 0f), new Vector3(_width, _height, 0.08f));
        SetPart(_front, new Vector3(0f, center, -0.041f), new Vector3(_width, _height, 1f));
        SetPart(_back, new Vector3(0f, center, 0.041f), new Vector3(_width, _height, 1f));
        SetPart(_frame[0], new Vector3(0f, _clearance + border * 0.5f, 0f), new Vector3(_width + border * 2f, border, 0.12f));
        SetPart(_frame[1], new Vector3(0f, _clearance + _height + border * 1.5f, 0f), new Vector3(_width + border * 2f, border, 0.12f));
        for(int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            SetPart(_frame[i + 2], new Vector3(side * (_width + border) * 0.5f, center, 0f), new Vector3(border, _height, 0.12f));
            float x = side * _width * 0.35f;
            float postHeight = _clearance + _height * 0.55f;
            SetPart(_posts[i], new Vector3(x, postHeight * 0.5f, 0.11f), new Vector3(0.08f, postHeight, 0.08f));
            SetPart(_feet[i], new Vector3(x, 0.04f, 0.11f), new Vector3(0.24f, 0.08f, 0.6f));
        }
    }

    private static void SetPart(Transform part, Vector3 position, Vector3 scale)
    {
        part.localPosition = position;
        part.localScale = scale;
    }
}
