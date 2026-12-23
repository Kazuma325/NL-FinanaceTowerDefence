using System;
using System.Collections.Generic;
using UnityEngine;

public class PriceHistoryManager : MonoBehaviour
{
    public static PriceHistoryManager Instance { get; private set; }

    [Header("History Settings")]
    [SerializeField] private int maxHistoryLength = 300; // 1秒更新なら直近5分分

    // キー: StockId / ResourceType(int) / BondId
    private readonly Dictionary<int, List<double>> _stockHistory = new Dictionary<int, List<double>>();
    private readonly Dictionary<ResourceType, List<double>> _resourceHistory = new Dictionary<ResourceType, List<double>>();
    private readonly Dictionary<int, List<double>> _bondHistory = new Dictionary<int, List<double>>();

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
        // 株式
        if (StockMarketManager.Instance != null)
        {
            foreach (var kv in StockMarketManager.Instance.Stocks)
            {
                Append(_stockHistory, kv.Key, kv.Value.CurrentPrice);
            }
        }

        // 資源
        if (EconomyManager.Instance != null)
        {
            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            {
                double price = EconomyManager.Instance.GetResourceState(type).marketPrice;
                Append(_resourceHistory, type, price);
            }
        }

        // 債券
        if (BondAndLoanManager.Instance != null)
        {
            foreach (var kv in BondAndLoanManager.Instance.Bonds)
            {
                Append(_bondHistory, kv.Key, kv.Value.CurrentPrice);
            }
        }

        OnHistoryUpdated?.Invoke();
    }

    private void Append<TKey>(Dictionary<TKey, List<double>> dict, TKey key, double value)
    {
        if (!dict.TryGetValue(key, out List<double> list))
        {
            list = new List<double>(maxHistoryLength);
            dict[key] = list;
        }

        list.Add(value);
        if (list.Count > maxHistoryLength)
        {
            list.RemoveAt(0);
        }
    }

    // --- UIチャート描画用の取得API ---

    public IReadOnlyList<double> GetStockHistory(int stockId)
    {
        return _stockHistory.TryGetValue(stockId, out var list) ? list : Array.Empty<double>();
    }

    public IReadOnlyList<double> GetResourceHistory(ResourceType type)
    {
        return _resourceHistory.TryGetValue(type, out var list) ? list : Array.Empty<double>();
    }

    public IReadOnlyList<double> GetBondHistory(int bondId)
    {
        return _bondHistory.TryGetValue(bondId, out var list) ? list : Array.Empty<double>();
    }

    public void ClearAll()
    {
        _stockHistory.Clear();
        _resourceHistory.Clear();
        _bondHistory.Clear();
    }
}