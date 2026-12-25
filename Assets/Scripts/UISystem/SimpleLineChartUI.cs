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
    private readonly List<PricePoint> _pointsData = new List<PricePoint>();
    private int _ticksPerWave = 60;
    private int _displayWaveSpan = 1; // 1Wなら1, 3Wなら3
    private int _startWave = 1;
    private bool _isLast30Mode = false;

    public double MinValue { get; private set; }
    public double MaxValue { get; private set; }

    public void SetWaveData(IReadOnlyList<PricePoint> history, int ticksPerWave, int startWave, int displayWaveSpan, bool isLast30Mode = false)
    {
        _pointsData.Clear();
        if (history != null)
        {
            for (int i = 0; i < history.Count; i++) _pointsData.Add(history[i]);
        }

        _ticksPerWave = Mathf.Max(1, ticksPerWave);
        _startWave = Mathf.Max(1, startWave);
        _displayWaveSpan = Mathf.Max(1, displayWaveSpan);
        _isLast30Mode = isLast30Mode;

        // Min/Max と色判定（既存と同じ）
        if (_pointsData.Count > 0)
        {
            MinValue = double.MaxValue;
            MaxValue = double.MinValue;
            for (int i = 0; i < _pointsData.Count; i++)
            {
                double p = _pointsData[i].price;
                if (p < MinValue) MinValue = p;
                if (p > MaxValue) MaxValue = p;
            }

            if (autoColorByTrend)
            {
                double first = _pointsData[0].price;
                double last = _pointsData[_pointsData.Count - 1].price;
                color = last > first ? upColor : (last < first ? downColor : flatColor);
            }
        }

        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (_pointsData.Count < 2) return;

        Rect rect = GetPixelAdjustedRect();
        float width = rect.width;
        float height = rect.height;

        double range = MaxValue - MinValue;
        bool isFlat = range <= 1e-6;
        float paddingY = height * 0.08f;
        float usableHeight = Mathf.Max(1f, height - paddingY * 2f);

        int totalSlots = _isLast30Mode ? 30 : (_ticksPerWave * _displayWaveSpan);
        int divisor = Mathf.Max(1, totalSlots - 1);

        Vector2[] screenPoints = new Vector2[_pointsData.Count];
        for (int i = 0; i < _pointsData.Count; i++)
        {
            float tX;
            if (_isLast30Mode)
            {
                tX = (float)i / divisor;
            }
            else
            {
                // ★ (経過Wave数 × 1WaveのTick数) + Wave内Tick数 で絶対位置を決める
                int waveOffset = _pointsData[i].wave - _startWave;
                int absoluteTick = waveOffset * _ticksPerWave + _pointsData[i].tickInWave;
                tX = Mathf.Clamp01((float)absoluteTick / divisor);
            }

            float tY = isFlat ? 0.5f : (float)((_pointsData[i].price - MinValue) / range);
            screenPoints[i] = new Vector2(rect.xMin + tX * width, rect.yMin + paddingY + tY * usableHeight);
        }

        float halfThickness = lineThickness * 0.5f;
        for (int i = 0; i < screenPoints.Length - 1; i++)
        {
            // ★ Waveが変わった境界（早期終了など）では線を引かず空白にする
            if (!_isLast30Mode && _pointsData[i].wave != _pointsData[i + 1].wave)
            {
                continue;
            }

            Vector2 p0 = screenPoints[i];
            Vector2 p1 = screenPoints[i + 1];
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