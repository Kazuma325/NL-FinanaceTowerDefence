using System;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class MarketWindowUI : MonoBehaviour
{
    public enum MarketTab
    {
        Stock = 0,
        Resource = 1,
        BondAndLoan = 2,
        OptionAndInsurance = 3
    }

    [Header("Window Root")]
    [SerializeField] private GameObject windowPanel;

    [Header("Tabs")]
    [SerializeField] private GameObject stockTabPanel;
    [SerializeField] private GameObject resourceTabPanel;
    [SerializeField] private GameObject bondTabPanel;
    [SerializeField] private GameObject optionTabPanel;

    [Header("Chart Card Prefab & Containers")]
    [SerializeField] private MarketChartCardUI chartCardPrefab;
    [SerializeField] private Transform stockListContainer;
    [SerializeField] private Transform resourceListContainer;
    [SerializeField] private Transform bondListContainer;

    [Header("Detail Chart (任意・選択中銘柄の拡大チャート)")]
    [SerializeField] private SimpleLineChartUI priceChart;
    [SerializeField] private TMP_Text chartMaxText;
    [SerializeField] private TMP_Text chartMinText;

    [Header("Stock UI (TextMeshPro)")]
    [SerializeField] private TMP_Text stockInfoText;
    [SerializeField] private TMP_Text stockHoldingText;
    [SerializeField] private TMP_InputField stockQtyInput;
    [SerializeField] private Slider stockQtySlider;
    [SerializeField] private TMP_InputField stockLeverageInput;

    [Header("Resource UI (TextMeshPro)")]
    [SerializeField] private TMP_Text resourceInfoText;
    [SerializeField] private TMP_InputField resourceQtyInput;
    [SerializeField] private Slider resourceQtySlider;

    [Header("Bond & Loan UI (TextMeshPro)")]
    [SerializeField] private TMP_Text bondInfoText;
    [SerializeField] private TMP_InputField bondQtyInput;
    [SerializeField] private Slider bondQtySlider;
    [SerializeField] private TMP_Text loanInfoText;
    [SerializeField] private TMP_InputField loanAmountInput;

    [Header("Option & Insurance UI (TextMeshPro)")]
    [SerializeField] private TMP_Text optionInfoText;

    [Header("Feedback")]
    [SerializeField] private TMP_Text messageText;

    [Header("Context Menu Reference")]
    [SerializeField] private FacilityContextMenuUI facilityContextMenu;

    private MarketTab _currentTab = MarketTab.Stock;
    private ChartTimeframe _currentTimeframe = ChartTimeframe.Last30;

    private int _selectedStockId = -1;
    private ResourceType _selectedResource = ResourceType.Wood;
    private int _selectedBondId = -1;

    private readonly Dictionary<int, MarketChartCardUI> _stockCards = new Dictionary<int, MarketChartCardUI>();
    private readonly Dictionary<ResourceType, MarketChartCardUI> _resourceCards = new Dictionary<ResourceType, MarketChartCardUI>();
    private readonly Dictionary<int, MarketChartCardUI> _bondCards = new Dictionary<int, MarketChartCardUI>();

    private bool _isMarketSubscribed = false;
    private bool _isHistorySubscribed = false;
    private bool _isFacilityContextMenuSubscribed = false;

    private void Awake()
    {
        BindSliderAndInput(stockQtySlider, stockQtyInput, isInteger: true);
        BindSliderAndInput(resourceQtySlider, resourceQtyInput, isInteger: false);
        BindSliderAndInput(bondQtySlider, bondQtyInput, isInteger: true);
    }

    private void Start()
    {
        SubscribeEvents();
        RebuildAllLists();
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
        if (_isMarketSubscribed && _isHistorySubscribed && _isFacilityContextMenuSubscribed) return;
        if (!_isMarketSubscribed && MarketManager.Instance != null)
        {
            MarketManager.Instance.OnMarketTick += HandleMarketTick;
            _isMarketSubscribed = true;
        }
        if (!_isHistorySubscribed && PriceHistoryManager.Instance != null)
        {
            PriceHistoryManager.Instance.OnHistoryUpdated += HandleHistoryUpdated;
            _isHistorySubscribed = true;
        }
        if (!_isFacilityContextMenuSubscribed && facilityContextMenu != null)
        {
            facilityContextMenu.OnRequestOpenStock += OpenStockById;
            _isFacilityContextMenuSubscribed = true;
        }
    }

    private void UnsubscribeEvents()
    {
        if (!_isMarketSubscribed && !_isHistorySubscribed && !_isFacilityContextMenuSubscribed) return;

        if (MarketManager.Instance != null)
        {
            MarketManager.Instance.OnMarketTick -= HandleMarketTick;
            _isMarketSubscribed = false;
        }
        if (PriceHistoryManager.Instance != null)
        {
            PriceHistoryManager.Instance.OnHistoryUpdated -= HandleHistoryUpdated;
            _isHistorySubscribed = false;
        }
        if (facilityContextMenu != null)
        {
            facilityContextMenu.OnRequestOpenStock -= OpenStockById;
            _isFacilityContextMenuSubscribed = false;
        }
    }

    private void HandleMarketTick()
    {
        if (windowPanel == null || !windowPanel.activeSelf) return;
        RefreshCurrentTab();
        UpdateAllCards();
    }

    private void HandleHistoryUpdated()
    {
        if (windowPanel == null || !windowPanel.activeSelf) return;
        UpdateAllCards();
        RefreshDetailChart();
    }

    private void GetChartParams(out int ticksPerWave, out int startWave, out int displayWaveSpan, out bool isLast30Mode)
    {
        ticksPerWave = BattleManager.Instance != null
            ? Mathf.Max(1, Mathf.RoundToInt(BattleManager.Instance.WaveDurationSeconds))
            : 60;

        int currentWave = GameManager.Instance != null ? GameManager.Instance.State.currentWave : 1;

        switch (_currentTimeframe)
        {
            case ChartTimeframe.Last30:
                startWave = currentWave;
                displayWaveSpan = 1;
                isLast30Mode = true;
                break;

            case ChartTimeframe.CurrentWave:
                startWave = currentWave;
                displayWaveSpan = 1;
                isLast30Mode = false;
                break;

            case ChartTimeframe.Last3Waves:
                startWave = Mathf.Max(1, currentWave - 2);
                displayWaveSpan = 3;
                isLast30Mode = false;
                break;

            case ChartTimeframe.All:
            default:
                startWave = 1;
                displayWaveSpan = Mathf.Max(1, currentWave);
                isLast30Mode = false;
                break;
        }
    }

    private void BindSliderAndInput(Slider slider, TMP_InputField input, bool isInteger)
    {
        if (slider == null || input == null) return;

        slider.onValueChanged.AddListener(val =>
        {
            string text = isInteger ? Mathf.RoundToInt(val).ToString() : val.ToString("F1");
            input.SetTextWithoutNotify(text);
        });

        input.onEndEdit.AddListener(text =>
        {
            if (float.TryParse(text, out float val))
            {
                val = Mathf.Clamp(val, slider.minValue, slider.maxValue);
                slider.SetValueWithoutNotify(val);
                string formatted = isInteger ? Mathf.RoundToInt(val).ToString() : val.ToString("F1");
                input.SetTextWithoutNotify(formatted);
            }
        });
    }

    // --- ウィンドウ開閉・タブ・期間切替 ---

    public void OpenWindow()
    {
        OpenWindow(MarketTab.Stock);
    }

    public void OpenWindow(MarketTab tab)
    {
        if (windowPanel != null) windowPanel.SetActive(true);
        RebuildAllLists();
        SwitchTab(tab);
    }

    public void CloseWindow()
    {
        if (windowPanel != null) windowPanel.SetActive(false);
    }

    public void SwitchTab(int tabIndex)
    {
        SwitchTab((MarketTab)tabIndex);
    }

    public void SwitchTab(MarketTab tab)
    {
        _currentTab = tab;
        if (stockTabPanel != null) stockTabPanel.SetActive(tab == MarketTab.Stock);
        if (resourceTabPanel != null) resourceTabPanel.SetActive(tab == MarketTab.Resource);
        if (bondTabPanel != null) bondTabPanel.SetActive(tab == MarketTab.BondAndLoan);
        if (optionTabPanel != null) optionTabPanel.SetActive(tab == MarketTab.OptionAndInsurance);

        RefreshCurrentTab();
        UpdateAllCards();
        RefreshDetailChart();
    }

    // 期間切替ボタンの OnClick() に接続 (0:Last30, 1:CurrentWave, 2:Last3Waves, 3:All)
    public void SetTimeframe(int timeframeIndex)
    {
        _currentTimeframe = (ChartTimeframe)Mathf.Clamp(timeframeIndex, 0, 3);
        UpdateAllCards();
        RefreshDetailChart();
    }

    public void OpenStockById(int stockId)
    {
        _selectedStockId = stockId;
        OpenWindow(MarketTab.Stock);
    }

    public void SelectResource(int resourceTypeIndex)
    {
        _selectedResource = (ResourceType)resourceTypeIndex;
        RefreshCurrentTab();
        RefreshDetailChart();
    }

    public void SelectBond(int bondId)
    {
        _selectedBondId = bondId;
        RefreshCurrentTab();
        RefreshDetailChart();
    }

    // --- チャートカード一覧の生成・更新 ---

    public void RebuildAllLists()
    {
        BuildStockCards();
        BuildResourceCards();
        BuildBondCards();
        UpdateAllCards();
    }

    private void BuildStockCards()
    {
        if (stockListContainer == null || chartCardPrefab == null || StockMarketManager.Instance == null) return;

        ClearContainer(stockListContainer);
        _stockCards.Clear();

        foreach (var kv in StockMarketManager.Instance.Stocks)
        {
            Stock s = kv.Value;
            if (_selectedStockId < 0) _selectedStockId = s.Id;

            MarketChartCardUI card = Instantiate(chartCardPrefab, stockListContainer);
            int capturedId = s.Id;
            card.Setup(s.Symbol, () =>
            {
                _selectedStockId = capturedId;
                RefreshStockInfo();
                RefreshDetailChart();
            });
            _stockCards[s.Id] = card;
        }
    }

    private void BuildResourceCards()
    {
        if (resourceListContainer == null || chartCardPrefab == null || EconomyManager.Instance == null) return;

        ClearContainer(resourceListContainer);
        _resourceCards.Clear();

        foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
        {
            MarketChartCardUI card = Instantiate(chartCardPrefab, resourceListContainer);
            ResourceType capturedType = type;
            card.Setup(type.ToString(), () =>
            {
                _selectedResource = capturedType;
                RefreshResourceInfo();
                RefreshDetailChart();
            });
            _resourceCards[type] = card;
        }
    }

    private void BuildBondCards()
    {
        if (bondListContainer == null || chartCardPrefab == null || BondAndLoanManager.Instance == null) return;

        ClearContainer(bondListContainer);
        _bondCards.Clear();

        foreach (var kv in BondAndLoanManager.Instance.Bonds)
        {
            Bond b = kv.Value;
            if (_selectedBondId < 0) _selectedBondId = b.Id;

            MarketChartCardUI card = Instantiate(chartCardPrefab, bondListContainer);
            int capturedId = b.Id;
            card.Setup(b.Symbol, () =>
            {
                _selectedBondId = capturedId;
                RefreshBondInfo();
                RefreshDetailChart();
            });
            _bondCards[b.Id] = card;
        }
    }

    private void UpdateAllCards()
    {
        if (PriceHistoryManager.Instance == null) return;
        GetChartParams(out int ticksPerWave, out int startWave, out int displayWaveSpan, out bool isLast30Mode);

        if (StockMarketManager.Instance != null)
        {
            foreach (var kv in _stockCards)
            {
                if (StockMarketManager.Instance.Stocks.TryGetValue(kv.Key, out Stock s))
                {
                    var history = PriceHistoryManager.Instance.GetStockHistoryPoints(kv.Key, _currentTimeframe);
                    kv.Value.UpdateView(s.CurrentPrice, history, ticksPerWave, startWave, displayWaveSpan, isLast30Mode);
                }
            }
        }

        if (EconomyManager.Instance != null)
        {
            foreach (var kv in _resourceCards)
            {
                var state = EconomyManager.Instance.GetResourceState(kv.Key);
                var history = PriceHistoryManager.Instance.GetResourceHistoryPoints(kv.Key, _currentTimeframe);
                kv.Value.UpdateView(state.marketPrice, history, ticksPerWave, startWave, displayWaveSpan, isLast30Mode);
            }
        }

        if (BondAndLoanManager.Instance != null)
        {
            foreach (var kv in _bondCards)
            {
                if (BondAndLoanManager.Instance.Bonds.TryGetValue(kv.Key, out Bond b))
                {
                    var history = PriceHistoryManager.Instance.GetBondHistoryPoints(kv.Key, _currentTimeframe);
                    kv.Value.UpdateView(b.CurrentPrice, history, ticksPerWave, startWave, displayWaveSpan, isLast30Mode);
                }
            }
        }
    }

    private void ClearContainer(Transform container)
    {
        for (int i = container.childCount - 1; i >= 0; i--)
        {
            Destroy(container.GetChild(i).gameObject);
        }
    }

    // --- 情報・拡大チャート更新 ---

    public void RefreshCurrentTab()
    {
        if (windowPanel == null || !windowPanel.activeSelf) return;

        switch (_currentTab)
        {
            case MarketTab.Stock:
                RefreshStockInfo();
                break;
            case MarketTab.Resource:
                RefreshResourceInfo();
                break;
            case MarketTab.BondAndLoan:
                RefreshBondInfo();
                break;
            case MarketTab.OptionAndInsurance:
                RefreshOptionInfo();
                break;
        }
    }

    private void RefreshDetailChart()
    {
        if (priceChart == null || PriceHistoryManager.Instance == null) return;
        if (windowPanel == null || !windowPanel.activeSelf) return;

        IReadOnlyList<PricePoint> history = null;
        switch (_currentTab)
        {
            case MarketTab.Stock:
                if (_selectedStockId >= 0)
                    history = PriceHistoryManager.Instance.GetStockHistoryPoints(_selectedStockId, _currentTimeframe);
                break;
            case MarketTab.Resource:
                history = PriceHistoryManager.Instance.GetResourceHistoryPoints(_selectedResource, _currentTimeframe);
                break;
            case MarketTab.BondAndLoan:
                if (_selectedBondId >= 0)
                    history = PriceHistoryManager.Instance.GetBondHistoryPoints(_selectedBondId, _currentTimeframe);
                break;
        }

        GetChartParams(out int ticksPerWave, out int startWave, out int displayWaveSpan, out bool isLast30Mode);
        priceChart.SetWaveData(history, ticksPerWave, startWave, displayWaveSpan, isLast30Mode);

        bool hasData = history != null && history.Count > 0;
        if (chartMaxText != null) chartMaxText.text = hasData ? $"{priceChart.MaxValue:N2}" : "-";
        if (chartMinText != null) chartMinText.text = hasData ? $"{priceChart.MinValue:N2}" : "-";
    }

    private void RefreshStockInfo()
    {
        if (stockInfoText == null || StockMarketManager.Instance == null) return;

        if (_selectedStockId < 0 || !StockMarketManager.Instance.Stocks.TryGetValue(_selectedStockId, out Stock stock))
        {
            stockInfoText.text = "銘柄を選択してください";
            if (stockHoldingText != null) stockHoldingText.text = "";
            return;
        }

        string status = stock.IsTradable ? "取引可能" : "破壊済み（取引不可）";
        stockInfoText.text = $"{stock.Symbol} ({stock.Kind})\n価格: {stock.CurrentPrice:N2}\n状態: {status}";

        if (stockHoldingText != null)
        {
            stockHoldingText.text = $"発行済株式: {stock.IssuedShares:N0}";
        }
    }

    private void RefreshResourceInfo()
    {
        if (resourceInfoText == null || EconomyManager.Instance == null) return;
        ResourceState state = EconomyManager.Instance.GetResourceState(_selectedResource);
        resourceInfoText.text = $"{_selectedResource}\n保有量: {state.amount:F1}\n市場価格: {state.marketPrice:N2}";
    }

    private void RefreshBondInfo()
    {
        if (bondInfoText != null && BondAndLoanManager.Instance != null)
        {
            if (_selectedBondId < 0 || !BondAndLoanManager.Instance.Bonds.TryGetValue(_selectedBondId, out Bond bond))
            {
                bondInfoText.text = "債券を選択してください";
            }
            else
            {
                bondInfoText.text = $"{bond.Symbol} ({bond.Type})\n価格: {bond.CurrentPrice:N2}\n利率: {bond.CouponRate * 100:F1}%";
            }
        }

        if (loanInfoText != null && GameManager.Instance != null)
        {
            loanInfoText.text = $"現金残高: {GameManager.Instance.State.cash:N0}";
        }
    }

    private void RefreshOptionInfo()
    {
        if (optionInfoText == null) return;
        optionInfoText.text = "オプション・保険取引は現在準備中です。";
    }

    // --- 取引ボタン用コールバック ---

    public void OnClickBuySpotStock()
    {
        if (StockMarketManager.Instance == null || !TryParseInt(stockQtyInput, out int qty)) return;
        bool ok = StockMarketManager.Instance.BuySpot(_selectedStockId, qty);
        SetMessage(ok ? "現物買いを実行しました。" : "現物買いに失敗しました。");
        RefreshStockInfo();
    }

    public void OnClickOpenMarginLong()
    {
        if (StockMarketManager.Instance == null || !TryParseInt(stockQtyInput, out int qty)) return;
        double lev = TryParseDouble(stockLeverageInput, out double l) ? l : 2.0;
        bool ok = StockMarketManager.Instance.OpenMarginLong(_selectedStockId, qty, lev);
        SetMessage(ok ? "信用買い建玉を作成しました。" : "信用買いに失敗しました。");
        RefreshStockInfo();
    }

    public void OnClickOpenShort()
    {
        if (StockMarketManager.Instance == null || !TryParseInt(stockQtyInput, out int qty)) return;
        bool ok = StockMarketManager.Instance.OpenShort(_selectedStockId, qty);
        SetMessage(ok ? "空売り建玉を作成しました。" : "空売りに失敗しました。");
        RefreshStockInfo();
    }

    public void OnClickBuyResource()
    {
        if (EconomyManager.Instance == null || !TryParseFloat(resourceQtyInput, out float qty)) return;
        bool ok = EconomyManager.Instance.BuyResource(_selectedResource, qty);
        SetMessage(ok ? "資源を購入しました。" : "資源購入に失敗しました。");
        RefreshResourceInfo();
    }

    public void OnClickSellResource()
    {
        if (EconomyManager.Instance == null || !TryParseFloat(resourceQtyInput, out float qty)) return;
        bool ok = EconomyManager.Instance.SellResource(_selectedResource, qty);
        SetMessage(ok ? "資源を売却しました。" : "資源売却に失敗しました。");
        RefreshResourceInfo();
    }

    public void OnClickBuyBond()
    {
        if (BondAndLoanManager.Instance == null || !TryParseInt(bondQtyInput, out int qty)) return;
        bool ok = BondAndLoanManager.Instance.BuyBond(_selectedBondId, qty);
        SetMessage(ok ? "債券を購入しました。" : "債券購入に失敗しました（Strategy Phaseのみ可）。");
        RefreshBondInfo();
    }

    public void OnClickSellBond()
    {
        if (BondAndLoanManager.Instance == null || !TryParseInt(bondQtyInput, out int qty)) return;
        bool ok = BondAndLoanManager.Instance.SellBond(_selectedBondId, qty);
        SetMessage(ok ? "債券を売却しました。" : "債券売却に失敗しました（Strategy Phaseのみ可）。");
        RefreshBondInfo();
    }

    private void SetMessage(string msg)
    {
        if (messageText != null) messageText.text = msg;
    }

    private bool TryParseInt(TMP_InputField field, out int value)
    {
        value = 0;
        return field != null && int.TryParse(field.text, out value) && value > 0;
    }

    private bool TryParseFloat(TMP_InputField field, out float value)
    {
        value = 0f;
        return field != null && float.TryParse(field.text, out value) && value > 0f;
    }

    private bool TryParseDouble(TMP_InputField field, out double value)
    {
        value = 0.0;
        return field != null && double.TryParse(field.text, out value) && value > 0.0;
    }
}