using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class StockMarketManager : MonoBehaviour
{
    public static StockMarketManager Instance { get; private set; }

    [Header("Margin Settings (暫定)")]
    [SerializeField] private double maxLeverage = 3.0;
    [SerializeField] private double maintenanceMarginRate = 1.0; // 100%

    [Header("Company Stock Settings")]
    [SerializeField] private double defaultPotentialStockValue = 50.0; // 会社の潜在的な基礎株価（暫定）

    private readonly Dictionary<int, Stock> _stocks = new Dictionary<int, Stock>();
    private readonly List<StockPosition> _positions = new List<StockPosition>();

    private bool _isSubscribed = false;

    public IReadOnlyDictionary<int, Stock> Stocks => _stocks;
    public IReadOnlyList<StockPosition> Positions => _positions;

    public event Action<int> OnStockUpdated;
    public event Action<StockPosition> OnPositionClosed;
    public event Action OnForcedLiquidationExecuted;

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
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnFacilityDestroyed += HandleFacilityDestroyed;
            _isSubscribed = true;
        }
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnFacilityDestroyed -= HandleFacilityDestroyed;
            _isSubscribed = false;
        }
    }

    // --- 銘柄登録 ---

    public Stock RegisterStock(Stock stock)
    {
        if (stock == null) return null;
        _stocks[stock.Id] = stock;
        OnStockUpdated?.Invoke(stock.Id);
        return stock;
    }

    public Stock GetStockByFacilityId(int facilityId)
    {
        return _stocks.Values.FirstOrDefault(s => s.Kind == StockKind.Facility && s.LinkedFacilityId == facilityId);
    }

    // --- 現物取引（即時決済・手数料なし） ---

    public bool BuySpot(int stockId, int quantity)
    {
        Debug.Log($"BuySpot called: stockId={stockId}, quantity={quantity}");
        if (quantity <= 0 || GameManager.Instance == null) return false;
        Debug.Log($"GameManager.Instance.State.cash={GameManager.Instance.State.cash}");
        if (!_stocks.TryGetValue(stockId, out Stock stock) || !stock.IsTradable) return false;
        Debug.Log($"Stock found: {stock.Symbol}, CurrentPrice={stock.CurrentPrice}");

        double cost = stock.CurrentPrice * quantity;
        if (GameManager.Instance.State.cash < cost) return false;
        Debug.Log($"Cost={cost}, cash before purchase={GameManager.Instance.State.cash}");

        GameManager.Instance.State.cash -= cost;
        int posId = GameManager.Instance.State.IssueNextId();
        _positions.Add(new StockPosition(posId, stockId, PositionType.Spot, quantity, stock.CurrentPrice, 1.0));
        return true;
    }

    public bool SellSpot(int positionId, int quantity)
    {
        StockPosition pos = _positions.FirstOrDefault(p => p.PositionId == positionId && p.Type == PositionType.Spot);
        if (pos == null || quantity <= 0 || quantity > pos.Quantity) return false;
        if (!_stocks.TryGetValue(pos.StockId, out Stock stock) || !stock.IsTradable) return false;

        GameManager.Instance.State.cash += stock.CurrentPrice * quantity;
        pos.Quantity -= quantity;

        if (pos.Quantity <= 0)
        {
            _positions.Remove(pos);
            OnPositionClosed?.Invoke(pos);
        }
        return true;
    }

    /// 銘柄ID指定で現物株を売却する（古い建玉から順に消費するFIFO方式）
    public bool SellSpotByStockId(int stockId, int quantity)
    {
        if (quantity <= 0 || GameManager.Instance == null) return false;
        if (!_stocks.TryGetValue(stockId, out Stock stock) || !stock.IsTradable) return false;

        // 該当銘柄の現物建玉をすべて取得（建玉ID昇順＝買った順）
        var spotPositions = _positions
            .Where(p => p.StockId == stockId && p.Type == PositionType.Spot)
            .OrderBy(p => p.PositionId)
            .ToList();

        int totalOwned = spotPositions.Sum(p => p.Quantity);
        if (totalOwned < quantity) return false;

        int remainingToSell = quantity;
        foreach (var pos in spotPositions)
        {
            if (remainingToSell <= 0) break;

            int sellQty = Math.Min(pos.Quantity, remainingToSell);
            GameManager.Instance.State.cash += stock.CurrentPrice * sellQty;
            pos.Quantity -= sellQty;
            remainingToSell -= sellQty;

            if (pos.Quantity <= 0)
            {
                _positions.Remove(pos);
                OnPositionClosed?.Invoke(pos);
            }
        }

        return true;
    }

    // --- 信用買い ---

    public bool OpenMarginLong(int stockId, int quantity, double leverage)
    {
        if (quantity <= 0 || GameManager.Instance == null) return false;
        if (!_stocks.TryGetValue(stockId, out Stock stock) || !stock.IsTradable) return false;

        double clampedLev = Math.Min(Math.Max(1.0, leverage), maxLeverage);
        double requiredMargin = (stock.CurrentPrice * quantity) / clampedLev;

        // 暫定：現在の現金が新規必要証拠金以上あるか確認
        if (GetAvailableEquity() < GetTotalRequiredMargin() + requiredMargin) return false;

        int posId = GameManager.Instance.State.IssueNextId();
        _positions.Add(new StockPosition(posId, stockId, PositionType.MarginLong, quantity, stock.CurrentPrice, clampedLev));
        return true;
    }

    // --- 空売り ---

    public bool OpenShort(int stockId, int quantity, double leverage)
    {
        if (quantity <= 0 || GameManager.Instance == null) return false;
        if (!_stocks.TryGetValue(stockId, out Stock stock) || !stock.IsTradable) return false;

        // 発行済み株式数を基準とした上限チェック（暫定：発行株式数そのものを上限）
        int currentShortQty = _positions
            .Where(p => p.StockId == stockId && p.Type == PositionType.Short)
            .Sum(p => p.Quantity);
        if (currentShortQty + quantity > stock.IssuedShares) return false;

        double clampedLev = Math.Min(Math.Max(1.0, leverage), maxLeverage);
        double requiredMargin = (stock.CurrentPrice * quantity) / clampedLev;
        if (GetAvailableEquity() < GetTotalRequiredMargin() + requiredMargin) return false;

        int posId = GameManager.Instance.State.IssueNextId();
        _positions.Add(new StockPosition(posId, stockId, PositionType.Short, quantity, stock.CurrentPrice, clampedLev));
        return true;
    }

    // 建玉の手動決済（信用買い・空売り・全量決済）
    public bool CloseMarginPosition(int positionId)
    {
        StockPosition pos = _positions.FirstOrDefault(p => p.PositionId == positionId && p.IsMarginPosition);
        if (pos == null) return false;
        return CloseMarginPosition(positionId, pos.Quantity);
    }

    // ★ 追加：建玉の一部決済（数量指定）
    public bool CloseMarginPosition(int positionId, int quantity)
    {
        StockPosition pos = _positions.FirstOrDefault(p => p.PositionId == positionId && p.IsMarginPosition);
        if (pos == null || quantity <= 0 || quantity > pos.Quantity) return false;
        if (!_stocks.TryGetValue(pos.StockId, out Stock stock)) return false;

        // 保有数量のうち、決済する割合に応じて損益を計算して現金へ反映
        double totalPnl = pos.GetUnrealizedPnL(stock.CurrentPrice);
        double ratio = (double)quantity / pos.Quantity;
        double realizedPnl = totalPnl * ratio;

        GameManager.Instance.State.cash += realizedPnl;
        pos.Quantity -= quantity;

        if (pos.Quantity <= 0)
        {
            _positions.Remove(pos);
            OnPositionClosed?.Invoke(pos);
        }

        return true;
    }

    // --- 施設破壊時のイベント処理 ---

    private void HandleFacilityDestroyed(Facility facility)
    {
        Stock stock = GetStockByFacilityId(facility.Id);
        if (stock == null) return;

        stock.MarkAsDestroyed();

        // 空売りポジションは0円で決済、信用買いは全損で決済（確定・暫定）
        var relatedMarginPositions = _positions
            .Where(p => p.StockId == stock.Id && p.IsMarginPosition)
            .ToList();

        foreach (var pos in relatedMarginPositions)
        {
            double pnl = pos.GetUnrealizedPnL(0.0);
            GameManager.Instance.State.cash += pnl;
            _positions.Remove(pos);
            OnPositionClosed?.Invoke(pos);
        }

        OnStockUpdated?.Invoke(stock.Id);
    }

    // --- 証拠金維持率 & 強制決済 ---

    public double GetTotalRequiredMargin()
    {
        double total = 0.0;
        for (int i = 0; i < _positions.Count; i++)
        {
            var pos = _positions[i];
            if (!pos.IsMarginPosition) continue;
            if (_stocks.TryGetValue(pos.StockId, out Stock stock))
            {
                total += pos.GetRequiredMargin(stock.CurrentPrice);
            }
        }
        return total;
    }

    public double GetAvailableEquity()
    {
        double equity = GameManager.Instance != null ? GameManager.Instance.State.cash : 0.0;
        for (int i = 0; i < _positions.Count; i++)
        {
            var pos = _positions[i];
            if (!pos.IsMarginPosition) continue;
            if (_stocks.TryGetValue(pos.StockId, out Stock stock))
            {
                equity += pos.GetUnrealizedPnL(stock.CurrentPrice);
            }
        }
        return equity;
    }

    // 証拠金維持率（建玉がない場合は無限大扱い）
    public double GetMarginMaintenanceRatio()
    {
        double required = GetTotalRequiredMargin();
        if (required <= 0.0) return double.PositiveInfinity;
        return GetAvailableEquity() / required;
    }

    // Market更新時などに呼び出して強制決済判定を行う
    public void CheckAndExecuteForcedLiquidation()
    {
        if (GetMarginMaintenanceRatio() >= maintenanceMarginRate) return;

        bool liquidatedAny = false;

        while (GetMarginMaintenanceRatio() < maintenanceMarginRate)
        {
            // 含み損率が大きい建玉（同率はPositionId昇順）から決済
            var target = _positions
                .Where(p => p.IsMarginPosition && _stocks.ContainsKey(p.StockId))
                .OrderByDescending(p => p.GetUnrealizedLossRate(_stocks[p.StockId].CurrentPrice))
                .ThenBy(p => p.PositionId)
                .FirstOrDefault();

            if (target == null) break;

            CloseMarginPosition(target.PositionId);
            liquidatedAny = true;
        }

        if (liquidatedAny)
        {
            OnForcedLiquidationExecuted?.Invoke();
        }
    }

    /// 本社（企業）株の価格を「所属施設の平均株価 + 潜在株価」で再計算して更新する
    public void RecalculateCompanyStockPrice(string companyId, double potentialValue = -1.0)
    {
        if (CompanyManager.Instance == null) return;
        Company company = CompanyManager.Instance.GetCompany(companyId);
        if (company == null || company.StockId < 0) return;

        if (!_stocks.TryGetValue(company.StockId, out Stock companyStock) || !companyStock.IsTradable)
            return;

        // 1. その会社に紐づいていて、生存中の施設株の平均価格を計算
        double sumFacilityStockPrice = 0.0;
        int facilityStockCount = 0;

        foreach (var s in _stocks.Values)
        {
            if (s.Kind != StockKind.Facility || !s.IsTradable) continue;
            // CompanyManager に紐づく施設IDかどうか確認（Company.FacilityIds 等のリストがあればそれを使用）
            if (company.OwnedFacilityIds != null && company.OwnedFacilityIds.Contains(s.LinkedFacilityId))
            {
                sumFacilityStockPrice += s.CurrentPrice;
                facilityStockCount++;
            }
        }

        double avgFacilityPrice = facilityStockCount > 0 ? (sumFacilityStockPrice / facilityStockCount) : 0.0;

        // 2. 潜在株価（指定がなければデフォルト値）
        double basePotential = potentialValue >= 0.0 ? potentialValue : defaultPotentialStockValue;

        // 3. 新しい本社株価 = 所属施設の平均株価 + 潜在株価
        double newPrice = Math.Max(1.0, avgFacilityPrice + basePotential);
        companyStock.SetPrice(newPrice);

        OnStockUpdated?.Invoke(companyStock.Id);
    }
}