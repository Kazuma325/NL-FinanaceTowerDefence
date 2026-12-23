using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public class SimpleLineChartUI : MaskableGraphic
{
    [Header("Chart Style")]
    [SerializeField] private float lineThickness = 2.5f;
    [SerializeField] private Color upColor = new Color(0.2f, 0.85f, 0.45f, 1f);
    [SerializeField] private Color downColor = new Color(0.95f, 0.3f, 0.3f, 1f);
    [SerializeField] private Color flatColor = new Color(0.8f, 0.8f, 0.8f, 1f);
    [SerializeField] private bool autoColorByTrend = true;

    private readonly List<double> _values = new List<double>();

    public double MinValue { get; private set; }
    public double MaxValue { get; private set; }

    public void SetData(IReadOnlyList<double> history)
    {
        Debug.Log("SetData called");
        _values.Clear();
        if (history != null)
        {
            Debug.Log($"History count: {history.Count}");
            for (int i = 0; i < history.Count; i++)
            {
                _values.Add(history[i]);
            }
        }

        if (_values.Count > 0)
        {
            Debug.Log($"Calculating Min and Max values from {_values.Count} data points.");
            MinValue = double.MaxValue;
            MaxValue = double.MinValue;
            for (int i = 0; i < _values.Count; i++)
            {
                if (_values[i] < MinValue) MinValue = _values[i];
                if (_values[i] > MaxValue) MaxValue = _values[i];
            }

            if (autoColorByTrend)
            {
                double first = _values[0];
                double last = _values[_values.Count - 1];
                if (last > first) color = upColor;
                else if (last < first) color = downColor;
                else color = flatColor;
            }
        }

        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_values.Count < 2) return;

        Rect rect = GetPixelAdjustedRect();
        float width = rect.width;
        float height = rect.height;

        double range = MaxValue - MinValue;
        bool isFlat = range <= 1e-6;

        // 上下に少し余白を持たせる
        float paddingY = height * 0.08f;
        float usableHeight = Mathf.Max(1f, height - paddingY * 2f);

        Vector2[] points = new Vector2[_values.Count];
        for (int i = 0; i < _values.Count; i++)
        {
            float tX = (float)i / (_values.Count - 1);
            float tY = isFlat ? 0.5f : (float)((_values[i] - MinValue) / range);

            float x = rect.xMin + tX * width;
            float y = rect.yMin + paddingY + tY * usableHeight;
            points[i] = new Vector2(x, y);
        }

        // 各線分を四角形（Quad）として描画
        float halfThickness = lineThickness * 0.5f;
        for (int i = 0; i < points.Length - 1; i++)
        {
            Vector2 p0 = points[i];
            Vector2 p1 = points[i + 1];
            Vector2 dir = (p1 - p0).normalized;
            Vector2 normal = new Vector2(-dir.y, dir.x) * halfThickness;

            int idx = vh.currentVertCount;
            UIVertex vert = UIVertex.simpleVert;
            vert.color = color;

            vert.position = p0 + normal; vh.AddVert(vert);
            vert.position = p0 - normal; vh.AddVert(vert);
            vert.position = p1 - normal; vh.AddVert(vert);
            vert.position = p1 + normal; vh.AddVert(vert);

            vh.AddTriangle(idx, idx + 1, idx + 2);
            vh.AddTriangle(idx + 2, idx + 3, idx);
        }
    }
}