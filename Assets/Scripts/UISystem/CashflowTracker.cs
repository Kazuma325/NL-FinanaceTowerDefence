using System;
using System.Collections.Generic;
using UnityEngine;

public enum CashflowCategory
{
    // 収入
    Dividend,
    Interest,
    AssetSale,
    InsurancePayout,
    // 支出
    Construction,
    Repair,
    AssetPurchase
}

[Serializable]
public class WaveCashflow
{
    public int wave;
    public Dictionary<CashflowCategory, double> entries = new Dictionary<CashflowCategory, double>();

    public WaveCashflow(int wave)
    {
        this.wave = wave;
    }

    public void Add(CashflowCategory category, double amount)
    {
        if (amount <= 0) return;
        if (!entries.ContainsKey(category)) entries[category] = 0.0;
        entries[category] += amount;
    }

    public double Get(CashflowCategory category)
    {
        return entries.TryGetValue(category, out double v) ? v : 0.0;
    }

    public double TotalIncome =>
        Get(CashflowCategory.Dividend) +
        Get(CashflowCategory.Interest) +
        Get(CashflowCategory.AssetSale) +
        Get(CashflowCategory.InsurancePayout);

    public double TotalExpense =>
        Get(CashflowCategory.Construction) +
        Get(CashflowCategory.Repair) +
        Get(CashflowCategory.AssetPurchase);

    public double NetCashflow => TotalIncome - TotalExpense;
}

public class CashflowTracker : MonoBehaviour
{
    public static CashflowTracker Instance { get; private set; }

    private readonly List<WaveCashflow> _history = new List<WaveCashflow>();
    public IReadOnlyList<WaveCashflow> History => _history;

    public event Action OnCashflowUpdated;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    public WaveCashflow GetOrCreateWave(int wave)
    {
        for (int i = 0; i < _history.Count; i++)
        {
            if (_history[i].wave == wave) return _history[i];
        }
        var created = new WaveCashflow(wave);
        _history.Add(created);
        return created;
    }

    public void Record(CashflowCategory category, double amount)
    {
        if (amount <= 0) return;
        int wave = GameManager.Instance != null ? GameManager.Instance.State.currentWave : 1;
        GetOrCreateWave(wave).Add(category, amount);
        OnCashflowUpdated?.Invoke();
    }

    public List<PricePoint> GetNetCashflowChartPoints()
    {
        var points = new List<PricePoint>(_history.Count);
        for (int i = 0; i < _history.Count; i++)
        {
            points.Add(new PricePoint(_history[i].wave, 0, _history[i].NetCashflow));
        }
        return points;
    }
}