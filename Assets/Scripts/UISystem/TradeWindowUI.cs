using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TradeWindowUI : MonoBehaviour
{
    public enum TradeAssetType
    {
        Stock,
        Resource,
        Bond
    }

    [Header("Window Root")]
    [SerializeField] private GameObject windowPanel;

    [Header("Header & Shared Chart")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text priceText;
    [SerializeField] private SimpleLineChartUI priceChart;
    [SerializeField] private TMP_Text chartMaxText;
    [SerializeField] private TMP_Text chartMinText;

    [Header("Asset Panels")]
    [SerializeField] private GameObject stockPanel;
    [SerializeField] private GameObject resourcePanel;
    [SerializeField] private GameObject bondPanel;

    [Header("Stock UI")]
    [SerializeField] private TMP_Text stockInfoText;
    [SerializeField] private TMP_Text stockHoldingText;
    [SerializeField] private TMP_InputField stockQtyInput;
    [SerializeField] private Slider stockQtySlider;
    [SerializeField] private TMP_InputField stockLeverageInput;

    [Header("Stock Margin UI (トグル連動)")]
    [SerializeField] private Toggle stockMarginToggle;          // 信用取引トグル
    [SerializeField] private GameObject stockLeveragePanel;     // 倍率スライダー等を入れた親オブジェクト（トグルOFFで非表示）
    [SerializeField] private Slider stockLeverageSlider;        // 信用倍率スライダー（例: Min=1, Max=5）
    [SerializeField] private TMP_Text stockEstimateText;        // 取引金額 / 必要証拠金の表示

    [Header("Resource UI")]
    [SerializeField] private TMP_Text resourceInfoText;
    [SerializeField] private TMP_InputField resourceQtyInput;
    [SerializeField] private Slider resourceQtySlider;

    [Header("Bond UI")]
    [SerializeField] private TMP_Text bondInfoText;
    [SerializeField] private TMP_InputField bondQtyInput;
    [SerializeField] private Slider bondQtySlider;

    [Header("Feedback")]
    [SerializeField] private TMP_Text messageText;

    [Header("Optional References")]
    [SerializeField] private FacilityContextMenuUI facilityContextMenu;

    private TradeAssetType _assetType = TradeAssetType.Stock;
    private ChartTimeframe _currentTimeframe = ChartTimeframe.Last30;

    private int _selectedStockId = -1;
    private ResourceType _selectedResource = ResourceType.Wood;
    private int _selectedBondId = -1;

    private bool IsMarginMode => stockMarginToggle != null && stockMarginToggle.isOn;

    private bool _isMarketSubscribed = false;
    private bool _isHistorySubscribed = false;
    private bool _isContextMenuSubscribed = false;

    private void Awake()
    {
        BindSliderAndInput(stockQtySlider, stockQtyInput, isInteger: true);
        BindSliderAndInput(stockLeverageSlider, stockLeverageInput, isInteger: false);
        BindSliderAndInput(resourceQtySlider, resourceQtyInput, isInteger: false);
        BindSliderAndInput(bondQtySlider, bondQtyInput, isInteger: true);

        if (stockQtyInput != null) stockQtyInput.onValueChanged.AddListener(_ => UpdateStockEstimate());

        if (stockQtySlider != null) stockQtySlider.onValueChanged.AddListener(_ => UpdateStockEstimate());

        if (stockMarginToggle != null) stockMarginToggle.onValueChanged.AddListener(_ => { UpdateStockMarginUI(); UpdateStockEstimate(); });

        if (stockLeverageSlider != null) stockLeverageSlider.onValueChanged.AddListener(_ => { UpdateStockMarginUI(); UpdateStockEstimate(); });

        if (resourceQtyInput != null) resourceQtyInput.onValueChanged.AddListener(_ => UpdateStockEstimate());

        if (resourceQtySlider != null) resourceQtySlider.onValueChanged.AddListener(_ => UpdateStockEstimate());

        if (bondQtyInput != null) bondQtyInput.onValueChanged.AddListener(_ => UpdateStockEstimate());

        if (bondQtySlider != null) bondQtySlider.onValueChanged.AddListener(_ => UpdateStockEstimate());
    }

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
        if (_isMarketSubscribed && _isHistorySubscribed && _isContextMenuSubscribed) return;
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
        if (!_isContextMenuSubscribed && facilityContextMenu != null)
        {
            facilityContextMenu.OnRequestOpenStock += OpenStock;
            _isContextMenuSubscribed = true;
        }
    }

    private void UnsubscribeEvents()
    {
        if (_isMarketSubscribed && MarketManager.Instance != null)
        {
            MarketManager.Instance.OnMarketTick -= HandleMarketTick;
            _isMarketSubscribed = false;
        }

        if (_isHistorySubscribed && PriceHistoryManager.Instance != null)
        {
            PriceHistoryManager.Instance.OnHistoryUpdated -= HandleHistoryUpdated;
            _isHistorySubscribed = false;
        }

        if (_isContextMenuSubscribed && facilityContextMenu != null)
        {
            facilityContextMenu.OnRequestOpenStock -= OpenStock;
            _isContextMenuSubscribed = false;
        }
    }

    private void HandleMarketTick()
    {
        if (windowPanel == null || !windowPanel.activeSelf) return;
        RefreshInfo();
    }

    private void HandleHistoryUpdated()
    {
        if (windowPanel == null || !windowPanel.activeSelf) return;
        RefreshChart();
    }

    // --- 外部から呼ぶオープンAPI ---

    public void OpenStock(int stockId)
    {
        _assetType = TradeAssetType.Stock;
        _selectedStockId = stockId;
        ShowWindow();
    }

    public void OpenResource(ResourceType resourceType)
    {
        _assetType = TradeAssetType.Resource;
        _selectedResource = resourceType;
        ShowWindow();
    }

    public void OpenBond(int bondId)
    {
        _assetType = TradeAssetType.Bond;
        _selectedBondId = bondId;
        ShowWindow();
    }

    public void CloseWindow()
    {
        if (windowPanel != null) windowPanel.SetActive(false);
    }

    // 期間切替ボタン用 (0:Last30, 1:CurrentWave, 2:Last3Waves, 3:All)
    public void SetTimeframe(int timeframeIndex)
    {
        _currentTimeframe = (ChartTimeframe)Mathf.Clamp(timeframeIndex, 0, 3);
        RefreshChart();
    }

    private void ShowWindow()
    {
        if (windowPanel != null) windowPanel.SetActive(true);
        if (messageText != null) messageText.text = "";

        if (stockPanel != null) stockPanel.SetActive(_assetType == TradeAssetType.Stock);
        if (resourcePanel != null) resourcePanel.SetActive(_assetType == TradeAssetType.Resource);
        if (bondPanel != null) bondPanel.SetActive(_assetType == TradeAssetType.Bond);

        RefreshInfo();
        RefreshChart();
    }

    // --- 表示更新 ---

    private void RefreshInfo()
    {
        switch (_assetType)
        {
            case TradeAssetType.Stock:
                RefreshStockInfo();
                break;
            case TradeAssetType.Resource:
                RefreshResourceInfo();
                break;
            case TradeAssetType.Bond:
                RefreshBondInfo();
                break;
        }
    }

    private void RefreshStockInfo()
    {
        if (StockMarketManager.Instance == null || !_stockExists(_selectedStockId, out Stock stock))
        {
            if (titleText != null) titleText.text = "-";
            if (priceText != null) priceText.text = "-";
            if (stockInfoText != null) stockInfoText.text = "銘柄が見つかりません";
            if (stockEstimateText != null) stockEstimateText.text = "";
            return;
        }

        if (titleText != null) titleText.text = $"{stock.Symbol} ({stock.Kind})";
        if (priceText != null) priceText.text = $"{stock.CurrentPrice:N2}";

        string status = stock.IsTradable ? "取引可能" : "破壊済み（取引不可）";
        if (stockInfoText != null) stockInfoText.text = $"状態: {status}";
        if (stockHoldingText != null) stockHoldingText.text = $"発行済株式: {stock.IssuedShares:N0}";

        UpdateStockMarginUI();
    }

    private bool _stockExists(int id, out Stock stock)
    {
        stock = null;
        return id >= 0 && StockMarketManager.Instance.Stocks.TryGetValue(id, out stock);
    }

    private void RefreshResourceInfo()
    {
        if (EconomyManager.Instance == null) return;
        ResourceState state = EconomyManager.Instance.GetResourceState(_selectedResource);

        if (titleText != null) titleText.text = _selectedResource.ToString();
        if (priceText != null) priceText.text = $"{state.marketPrice:N2}";
        if (resourceInfoText != null)
            resourceInfoText.text = $"保有量: {state.amount:F1}\n市場価格: {state.marketPrice:N2}";
    }

    private void RefreshBondInfo()
    {
        if (BondAndLoanManager.Instance == null || !BondAndLoanManager.Instance.Bonds.TryGetValue(_selectedBondId, out Bond bond))
        {
            if (titleText != null) titleText.text = "-";
            if (priceText != null) priceText.text = "-";
            if (bondInfoText != null) bondInfoText.text = "債券が見つかりません";
            return;
        }

        if (titleText != null) titleText.text = $"{bond.Symbol} ({bond.Type})";
        if (priceText != null) priceText.text = $"{bond.CurrentPrice:N2}";
        if (bondInfoText != null)
            bondInfoText.text = $"利率: {bond.CouponRate * 100:F1}%";
    }

    private void RefreshChart()
    {
        if (priceChart == null || PriceHistoryManager.Instance == null) return;
        if (windowPanel == null || !windowPanel.activeSelf) return;

        IReadOnlyList<PricePoint> history = null;
        switch (_assetType)
        {
            case TradeAssetType.Stock:
                if (_selectedStockId >= 0)
                    history = PriceHistoryManager.Instance.GetStockHistoryPoints(_selectedStockId, _currentTimeframe);
                break;
            case TradeAssetType.Resource:
                history = PriceHistoryManager.Instance.GetResourceHistoryPoints(_selectedResource, _currentTimeframe);
                break;
            case TradeAssetType.Bond:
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

    private double GetSelectedLeverage()
    {
        if (stockLeverageSlider == null) return 2.0;
        return Mathf.Max(1f, stockLeverageSlider.value);
    }

    private void UpdateStockMarginUI()
    {
        if (stockLeveragePanel != null)
            stockLeveragePanel.SetActive(IsMarginMode);

        UpdateStockEstimate();
    }

    private void UpdateStockEstimate()
    {
        if (stockEstimateText == null) return;

        if (StockMarketManager.Instance == null || !_stockExists(_selectedStockId, out Stock stock))
        {
            stockEstimateText.text = "";
            return;
        }

        int qty = TryParseInt(stockQtyInput, out int parsed) ? parsed : 0;
        double totalAmount = stock.CurrentPrice * qty;

        if (IsMarginMode)
        {
            double leverage = GetSelectedLeverage();
            double requiredMargin = totalAmount / leverage;
            stockEstimateText.text = $"取引金額: {totalAmount:N2}\n必要証拠金: {requiredMargin:N2} ({leverage:F1}x)";
        }
        else
        {
            stockEstimateText.text = $"取引金額: {totalAmount:N2}";
        }
    }

    // --- 取引ボタン用コールバック ---

    // 株式の「買う」ボタン用（トグルONなら信用買い、OFFなら現物買い）
    public void OnClickStockBuy()
    {
        if (StockMarketManager.Instance == null || !TryParseInt(stockQtyInput, out int qty)) return;

        if (IsMarginMode)
        {
            double lev = GetSelectedLeverage();
            bool ok = StockMarketManager.Instance.OpenMarginLong(_selectedStockId, qty, lev);
            SetMessage(ok ? $"信用買い建玉を作成しました ({lev:F1}x)。" : "信用買いに失敗しました。");
        }
        else
        {
            bool ok = StockMarketManager.Instance.BuySpot(_selectedStockId, qty);
            SetMessage(ok ? "現物買いを実行しました。" : "現物買いに失敗しました。");
        }
        RefreshStockInfo();
    }

    // 株式の「売る」ボタン用（トグルONなら空売り、OFFなら現物売り）
    public void OnClickStockSell()
    {
        if (StockMarketManager.Instance == null || !TryParseInt(stockQtyInput, out int qty)) return;

        if (IsMarginMode)
        {
            double lev = GetSelectedLeverage();
            bool ok = StockMarketManager.Instance.OpenShort(_selectedStockId, qty, lev);
            SetMessage(ok ? "空売り建玉を作成しました。" : "空売りに失敗しました。");
        }
        else
        {
            bool ok = StockMarketManager.Instance.SellSpotByStockId(_selectedStockId, qty);
            SetMessage(ok ? "現物売りを実行しました。" : "現物売りに失敗しました。");
        }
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

    private void BindSliderAndInput(Slider slider, TMP_InputField input, bool isInteger)
    {
        if (slider == null || input == null) return;
        slider.onValueChanged.AddListener(val =>
        {
            input.SetTextWithoutNotify(isInteger ? Mathf.RoundToInt(val).ToString() : val.ToString("F1"));
        });
        input.onEndEdit.AddListener(text =>
        {
            if (float.TryParse(text, out float val))
            {
                val = Mathf.Clamp(val, slider.minValue, slider.maxValue);
                slider.SetValueWithoutNotify(val);
                input.SetTextWithoutNotify(isInteger ? Mathf.RoundToInt(val).ToString() : val.ToString("F1"));
            }
        });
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