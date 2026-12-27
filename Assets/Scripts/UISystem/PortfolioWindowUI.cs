using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

public class PortfolioWindowUI : MonoBehaviour
{
    public enum PortfolioSortKey
    {
        AssetType = 0,     // 資産の種類
        Symbol = 1,        // 銘柄名
        Quantity = 2,      // 保有数量
        AvgPrice = 3,      // 平均取得単価
        CurrentPrice = 4,  // 現在単価
        PnL = 5,           // 評価損益
        PnLRate = 6        // 損益率
    }

    private class PortfolioRowData
    {
        public string assetTypeLabel;
        public string symbol;
        public string closeLabel;
        public bool isIntegerQty;
        public float holdingQuantity;
        public double avgPrice;
        public double currentPrice;
        public double pnl;
        public double pnlRate;
        public Action<double> onClose;
        public Action onInfo;
    }

    [Header("Window Root")]
    [SerializeField] private GameObject windowPanel;

    [Header("Top Left: Asset Summary")]
    [SerializeField] private TMP_Text totalAssetText;
    [SerializeField] private TMP_Text cashText;
    [SerializeField] private TMP_Text stockSummaryText;
    [SerializeField] private TMP_Text bondSummaryText;
    [SerializeField] private TMP_Text resourceSummaryText;
    [SerializeField] private TMP_Text optionSummaryText;

    [Header("Top Right: Cashflow & Chart")]
    [SerializeField] private TMP_Text incomeText;
    [SerializeField] private TMP_Text expenseText;
    [SerializeField] private SimpleLineChartUI cashflowChart;

    [Header("Bottom: Holdings List")]
    [SerializeField] private PortfolioRowUI rowPrefab;
    [SerializeField] private Transform listContainer;

    [Header("References")]
    [SerializeField] private TradeWindowUI tradeWindow;

    [Header("Sort Headers (任意：▲/▼表示用)")]
    [SerializeField] private TMP_Text[] headerTexts; // インデックスが PortfolioSortKey の順と対応

    private static readonly string[] HeaderBaseLabels =
    {
        "種別", "銘柄", "保有数量", "平均取得", "現在単価", "評価損益", "損益率"
    };

    private PortfolioSortKey _sortKey = PortfolioSortKey.PnL;
    private bool _sortAscending = false; // デフォルトは降順

    private bool _isMarketSubscribed = false;
    private bool _isCashflowSubscribed = false;

    private void Start()
    {
        SubscribeEvents();
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void SubscribeEvents()
    {
        if (!_isMarketSubscribed && MarketManager.Instance != null)
        {
            MarketManager.Instance.OnMarketTick += RefreshAll;
            _isMarketSubscribed = true;
        }
        if (!_isCashflowSubscribed && CashflowTracker.Instance != null)
        {
            CashflowTracker.Instance.OnCashflowUpdated += RefreshCashflow;
            _isCashflowSubscribed = true;
        }
    }

    private void UnsubscribeEvents()
    {
        if (_isMarketSubscribed && MarketManager.Instance != null)
        {
            MarketManager.Instance.OnMarketTick -= RefreshAll;
        }
        _isMarketSubscribed = false;

        if (_isCashflowSubscribed && CashflowTracker.Instance != null)
        {
            CashflowTracker.Instance.OnCashflowUpdated -= RefreshCashflow;
        }
        _isCashflowSubscribed = false;
    }

    public void OpenWindow()
    {
        if (windowPanel != null) windowPanel.SetActive(true);
        RefreshAll();
    }

    public void CloseWindow()
    {
        if (windowPanel != null) windowPanel.SetActive(false);

        // ×ボタンなどで直接閉じられた場合、モードバーが Portfolio のままなら Default に戻す
        if (ModeBarUI.Instance != null && ModeBarUI.Instance.CurrentMode == UIMode.Portfolio)
        {
            ModeBarUI.Instance.SetMode(UIMode.Default);
        }
    }

    public void RefreshAll()
    {
        if (windowPanel == null || !windowPanel.activeSelf) return;

        double stockMarketValue = 0.0, stockPnL = 0.0;
        double resourceMarketValue = 0.0, resourcePnL = 0.0;
        double bondMarketValue = 0.0, bondPnL = 0.0;
        double optionMarketValue = 0.0, optionPnL = 0.0;

        RebuildRows(ref stockMarketValue, ref stockPnL, ref resourceMarketValue, ref resourcePnL);

        double cash = GameManager.Instance != null ? GameManager.Instance.State.cash : 0.0;
        double totalAsset = cash + stockMarketValue + bondMarketValue + resourceMarketValue + optionMarketValue;

        if (totalAssetText != null) totalAssetText.text = $"総資産: {totalAsset:N0}";
        if (cashText != null) cashText.text = $"現金: {cash:N0}";
        if (stockSummaryText != null) stockSummaryText.text = $"株式: {stockMarketValue:N0} ({FormatPnL(stockPnL)})";
        if (bondSummaryText != null) bondSummaryText.text = $"債券: {bondMarketValue:N0} ({FormatPnL(bondPnL)})";
        if (resourceSummaryText != null) resourceSummaryText.text = $"資源: {resourceMarketValue:N0} ({FormatPnL(resourcePnL)})";
        if (optionSummaryText != null) optionSummaryText.text = $"OP: {optionMarketValue:N0} ({FormatPnL(optionPnL)})";

        RefreshCashflow();
    }

    private void RefreshCashflow()
    {
        if (windowPanel == null || !windowPanel.activeSelf || CashflowTracker.Instance == null) return;

        int currentWave = GameManager.Instance != null ? GameManager.Instance.State.currentWave : 1;
        WaveCashflow cf = CashflowTracker.Instance.GetOrCreateWave(currentWave);

        if (incomeText != null)
        {
            incomeText.text =
                $"【収入】合計: {cf.TotalIncome:N0}\n" +
                $"配当: {cf.Get(CashflowCategory.Dividend):N0} / 利息: {cf.Get(CashflowCategory.Interest):N0}\n" +
                $"売却: {cf.Get(CashflowCategory.AssetSale):N0} / 保険金: {cf.Get(CashflowCategory.InsurancePayout):N0}";
        }

        if (expenseText != null)
        {
            expenseText.text =
                $"【支出】合計: {cf.TotalExpense:N0}\n" +
                $"建設: {cf.Get(CashflowCategory.Construction):N0} / 修理: {cf.Get(CashflowCategory.Repair):N0}\n" +
                $"購入: {cf.Get(CashflowCategory.AssetPurchase):N0}";
        }

        if (cashflowChart != null)
        {
            var points = CashflowTracker.Instance.GetNetCashflowChartPoints();
            cashflowChart.SetWaveData(points, 1, 1, Mathf.Max(1, currentWave), isLast30Mode: true);
        }
    }

    private void RebuildRows(
    ref double stockMarketValue,
    ref double stockPnL,
    ref double resourceMarketValue,
    ref double resourcePnL)
    {
        if (listContainer == null || rowPrefab == null) return;

        for (int i = listContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(listContainer.GetChild(i).gameObject);
        }

        var rowsData = new List<PortfolioRowData>();

        // 1. 株式（現物：銘柄ごとに合算）
        if (StockMarketManager.Instance != null)
        {
            var spotGroups = StockMarketManager.Instance.Positions
                .Where(p => p.Type == PositionType.Spot && p.Quantity > 0)
                .GroupBy(p => p.StockId);

            foreach (var group in spotGroups)
            {
                int stockId = group.Key;
                if (!StockMarketManager.Instance.Stocks.TryGetValue(stockId, out Stock stock)) continue;

                int totalQty = group.Sum(p => p.Quantity);
                double totalCost = group.Sum(p => p.EntryPrice * p.Quantity);
                double avgPrice = totalQty > 0 ? totalCost / totalQty : 0.0;
                double value = stock.CurrentPrice * totalQty;
                double pnl = value - totalCost;
                double pnlRate = totalCost > 1e-6 ? (pnl / totalCost) * 100.0 : 0.0;

                stockMarketValue += value;
                stockPnL += pnl;

                rowsData.Add(new PortfolioRowData
                {
                    assetTypeLabel = "株(現)",
                    symbol = stock.Symbol,
                    closeLabel = "売却",
                    isIntegerQty = true,
                    holdingQuantity = totalQty,
                    avgPrice = avgPrice,
                    currentPrice = stock.CurrentPrice,
                    pnl = pnl,
                    pnlRate = pnlRate,
                    onClose = qty =>
                    {
                        StockMarketManager.Instance.SellSpotByStockId(stockId, Mathf.RoundToInt((float)qty));
                        RefreshAll();
                    },
                    onInfo = () => tradeWindow?.OpenStock(stockId)
                });
            }

            // 2. 株式（信用買い・空売り：建玉ごと・一部決済対応）
            var marginPositions = StockMarketManager.Instance.Positions
                .Where(p => p.IsMarginPosition && p.Quantity > 0);

            foreach (var pos in marginPositions)
            {
                if (!StockMarketManager.Instance.Stocks.TryGetValue(pos.StockId, out Stock stock)) continue;

                double pnl = pos.GetUnrealizedPnL(stock.CurrentPrice);
                double totalCost = pos.EntryPrice * pos.Quantity;
                double pnlRate = totalCost > 1e-6 ? (pnl / totalCost) * 100.0 : 0.0;

                stockPnL += pnl;

                int capturedPosId = pos.PositionId;
                int capturedStockId = pos.StockId;

                rowsData.Add(new PortfolioRowData
                {
                    assetTypeLabel = pos.Type == PositionType.MarginLong ? "株(信買)" : "株(空売)",
                    symbol = stock.Symbol,
                    closeLabel = pos.Type == PositionType.MarginLong ? "決済" : "買戻",
                    isIntegerQty = true,
                    holdingQuantity = pos.Quantity,
                    avgPrice = pos.EntryPrice,
                    currentPrice = stock.CurrentPrice,
                    pnl = pnl,
                    pnlRate = pnlRate,
                    onClose = qty =>
                    {
                        StockMarketManager.Instance.CloseMarginPosition(capturedPosId, Mathf.RoundToInt((float)qty));
                        RefreshAll();
                    },
                    onInfo = () => tradeWindow?.OpenStock(capturedStockId)
                });
            }
        }

        // 3. 資源
        if (EconomyManager.Instance != null)
        {
            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            {
                ResourceState state = EconomyManager.Instance.GetResourceState(type);
                if (state.amount <= 0.01f) continue;

                double value = state.marketPrice * state.amount;
                resourceMarketValue += value;

                ResourceType captured = type;
                rowsData.Add(new PortfolioRowData
                {
                    assetTypeLabel = "資源",
                    symbol = type.ToString(),
                    closeLabel = "売却",
                    isIntegerQty = false,
                    holdingQuantity = state.amount,
                    avgPrice = 0.0,
                    currentPrice = state.marketPrice,
                    pnl = 0.0,
                    pnlRate = 0.0,
                    onClose = qty =>
                    {
                        EconomyManager.Instance.SellResource(captured, (float)qty);
                        RefreshAll();
                    },
                    onInfo = () => tradeWindow?.OpenResource(captured)
                });
            }
        }

        // ★ ソート実行
        rowsData.Sort((a, b) =>
        {
            int cmp = 0;
            switch (_sortKey)
            {
                case PortfolioSortKey.AssetType:
                    cmp = string.Compare(a.assetTypeLabel, b.assetTypeLabel, StringComparison.Ordinal);
                    break;
                case PortfolioSortKey.Symbol:
                    cmp = string.Compare(a.symbol, b.symbol, StringComparison.Ordinal);
                    break;
                case PortfolioSortKey.Quantity:
                    cmp = a.holdingQuantity.CompareTo(b.holdingQuantity);
                    break;
                case PortfolioSortKey.AvgPrice:
                    cmp = a.avgPrice.CompareTo(b.avgPrice);
                    break;
                case PortfolioSortKey.CurrentPrice:
                    cmp = a.currentPrice.CompareTo(b.currentPrice);
                    break;
                case PortfolioSortKey.PnL:
                    cmp = a.pnl.CompareTo(b.pnl);
                    break;
                case PortfolioSortKey.PnLRate:
                    cmp = a.pnlRate.CompareTo(b.pnlRate);
                    break;
            }
            return _sortAscending ? cmp : -cmp;
        });

        // ★ ソート順で UI 行を生成
        foreach (var data in rowsData)
        {
            PortfolioRowUI row = Instantiate(rowPrefab, listContainer);
            row.Setup(
                data.assetTypeLabel,
                data.symbol,
                data.closeLabel,
                data.isIntegerQty,
                data.holdingQuantity,
                allowPartialClose: true,
                onClose: data.onClose,
                onInfo: data.onInfo
            );
            row.UpdateValues(data.holdingQuantity, data.avgPrice, data.currentPrice, data.pnl, data.pnlRate);
        }
    }

    private string FormatPnL(double pnl)
    {
        string sign = pnl > 0 ? "+" : "";
        return $"{sign}{pnl:N0}";
    }

    // ヘッダーの OnClick() に接続 (0:種別, 1:銘柄, 2:保有数量, 3:平均取得, 4:現在単価, 5:評価損益, 6:損益率)
    public void OnClickSortHeader(int sortKeyIndex)
    {
        PortfolioSortKey clickedKey = (PortfolioSortKey)Mathf.Clamp(sortKeyIndex, 0, 6);

        if (_sortKey == clickedKey)
        {
            // 同じ列を押したら昇順⇔降順をトグル
            _sortAscending = !_sortAscending;
        }
        else
        {
            // 別の列を押したら降順から開始
            _sortKey = clickedKey;
            _sortAscending = false;
        }

        UpdateHeaderLabels();
        RefreshAll();
    }

    private void UpdateHeaderLabels()
    {
        if (headerTexts == null) return;

        for (int i = 0; i < headerTexts.Length && i < HeaderBaseLabels.Length; i++)
        {
            if (headerTexts[i] == null) continue;
            if (i == (int)_sortKey)
            {
                string arrow = _sortAscending ? " ▲" : " ▼";
                headerTexts[i].text = HeaderBaseLabels[i] + arrow;
            }
            else
            {
                headerTexts[i].text = HeaderBaseLabels[i];
            }
        }
    }
}