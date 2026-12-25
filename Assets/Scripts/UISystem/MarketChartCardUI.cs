using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MarketChartCardUI : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text symbolText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private TMP_Text changeText;
    [SerializeField] private SimpleLineChartUI miniChart;

    [Header("Colors")]
    [SerializeField] private Color upColor = new Color(0.2f, 0.85f, 0.45f, 1f);
    [SerializeField] private Color downColor = new Color(0.95f, 0.3f, 0.3f, 1f);
    [SerializeField] private Color flatColor = new Color(0.8f, 0.8f, 0.8f, 1f);

    public string Symbol { get; private set; }
    public double CurrentPrice { get; private set; }
    public double ChangePercent { get; private set; }

    public void Setup(string symbol, Action onClick)
    {
        Symbol = symbol;
        if (symbolText != null) symbolText.text = symbol;
        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            if (onClick != null) button.onClick.AddListener(() => onClick());
        }
    }

    public void UpdateView(
        double currentPrice,
        IReadOnlyList<PricePoint> history,
        int ticksPerWave,
        int startWave,
        int displayWaveSpan,
        bool isLast30Mode)
    {
        CurrentPrice = currentPrice;

        if (priceText != null) priceText.text = $"{currentPrice:N2}";

        if (changeText != null)
        {
            if (history != null && history.Count >= 2 && history[0].price > 1e-6)
            {
                double diff = currentPrice - history[0].price;
                double pct = (diff / history[0].price) * 100.0;
                ChangePercent = pct;
                string sign = diff > 0 ? "+" : "";
                changeText.text = $"{sign}{pct:F2}%";
                changeText.color = diff > 0 ? upColor : (diff < 0 ? downColor : flatColor);
            }
            else
            {
                ChangePercent = 0.0;
                changeText.text = "0.00%";
                changeText.color = flatColor;
            }
        }

        if (miniChart != null)
        {
            miniChart.SetWaveData(history, ticksPerWave, startWave, displayWaveSpan, isLast30Mode);
        }
    }
}