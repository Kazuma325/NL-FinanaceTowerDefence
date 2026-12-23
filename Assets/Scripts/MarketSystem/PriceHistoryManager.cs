using System;
using System.Collections.Generic;
using UnityEngine;

public enum ChartTimeframe
{
    Last30,
    CurrentWave,
    Last3Waves,
    All
}

[Serializable]
public struct PricePoint
{
    public int wave;
    public double price;

    public PricePoint(int wave, double price)
    {
        this.wave = wave;
        this.price = price;
    }
}

public class PriceHistoryManager : MonoBehaviour
{
    public static PriceHistoryManager Instance { get; private set; }

    [Header("History Settings")]
    [SerializeField] private int maxHistoryLength = 600; // 1秒更新なら約10分分

    private readonly Dictionary<int, List<PricePoint>> _stockHistory = new Dictionary<int, List<PricePoint>>();
    private readonly Dictionary<ResourceType, List<PricePoint>> _resourceHistory = new Dictionary<ResourceType, List<PricePoint>>();
    private readonly Dictionary<int, List<PricePoint>> _bondHistory = new Dictionary<int, List<PricePoint>>();

    private bool _isSubscribed = false;

    public event Action OnHistoryUpdated;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void Start()
    {
        SubscribeEvents();
    }

    private void SubscribeEvents()
    {
        if (_isSubscribed) return;
        if (MarketManager.Instance != null)
        {
            MarketManager.Instance.OnMarketTick += RecordSnapshot;
            _isSubscribed = true;
        }
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        if (MarketManager.Instance != null)
        {
            MarketManager.Instance.OnMarketTick -= RecordSnapshot;
        }
        _isSubscribed = false;
    }

    public void RecordSnapshot()
    {
        int wave = GameManager.Instance != null ? GameManager.Instance.State.currentWave : 1;

        if (StockMarketManager.Instance != null)
        {
            foreach (var kv in StockMarketManager.Instance.Stocks)
            {
                Append(_stockHistory, kv.Key, new PricePoint(wave, kv.Value.CurrentPrice));
            }
        }

        if (EconomyManager.Instance != null)
        {
            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            {
                double price = EconomyManager.Instance.GetResourceState(type).marketPrice;
                Append(_resourceHistory, type, new PricePoint(wave, price));
            }
        }

        if (BondAndLoanManager.Instance != null)
        {
            foreach (var kv in BondAndLoanManager.Instance.Bonds)
            {
                Append(_bondHistory, kv.Key, new PricePoint(wave, kv.Value.CurrentPrice));
            }
        }

        OnHistoryUpdated?.Invoke();
    }

    private void Append<TKey>(Dictionary<TKey, List<PricePoint>> dict, TKey key, PricePoint point)
    {
        if (!dict.TryGetValue(key, out List<PricePoint> list))
        {
            list = new List<PricePoint>(maxHistoryLength);
            dict[key] = list;
        }

        list.Add(point);
        if (list.Count > maxHistoryLength)
        {
            list.RemoveAt(0);
        }
    }

    // --- 期間フィルタ付き取得API ---

    public List<double> GetStockHistory(int stockId, ChartTimeframe timeframe)
    {
        return FilterByTimeframe(_stockHistory.TryGetValue(stockId, out var list) ? list : null, timeframe);
    }

    public List<double> GetResourceHistory(ResourceType type, ChartTimeframe timeframe)
    {
        return FilterByTimeframe(_resourceHistory.TryGetValue(type, out var list) ? list : null, timeframe);
    }

    public List<double> GetBondHistory(int bondId, ChartTimeframe timeframe)
    {
        return FilterByTimeframe(_bondHistory.TryGetValue(bondId, out var list) ? list : null, timeframe);
    }

    private List<double> FilterByTimeframe(List<PricePoint> source, ChartTimeframe timeframe)
    {
        var result = new List<double>();
        if (source == null || source.Count == 0) return result;

        int currentWave = GameManager.Instance != null ? GameManager.Instance.State.currentWave : 1;

        switch (timeframe)
        {
            case ChartTimeframe.Last30:
                int start = Mathf.Max(0, source.Count - 30);
                for (int i = start; i < source.Count; i++) result.Add(source[i].price);
                break;

            case ChartTimeframe.CurrentWave:
                for (int i = 0; i < source.Count; i++)
                {
                    if (source[i].wave == currentWave) result.Add(source[i].price);
                }
                break;

            case ChartTimeframe.Last3Waves:
                int minWave = Mathf.Max(1, currentWave - 2); // 例: Wave3なら 1,2,3
                for (int i = 0; i < source.Count; i++)
                {
                    if (source[i].wave >= minWave) result.Add(source[i].price);
                }
                break;

            case ChartTimeframe.All:
            default:
                for (int i = 0; i < source.Count; i++) result.Add(source[i].price);
                break;
        }

        return result;
    }

    public void ClearAll()
    {
        _stockHistory.Clear();
        _resourceHistory.Clear();
        _bondHistory.Clear();
    }
}