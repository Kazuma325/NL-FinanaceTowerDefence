using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MarketWindowUI : MonoBehaviour
{
    public enum MarketTab
    {
        Stock,
        Resource,
        Bond
    }

    [Header("Window Root")]
    [SerializeField] private GameObject windowPanel;

    [Header("Tabs")]
    [SerializeField] private GameObject stockTabPanel;
    [SerializeField] private GameObject resourceTabPanel;
    [SerializeField] private GameObject bondTabPanel;

    [Header("Stock UI (TextMeshPro)")]
    [SerializeField] private TMP_Text stockInfoText;
    [SerializeField] private TMP_InputField stockQtyInput;
    [SerializeField] private TMP_InputField stockLeverageInput;

    [Header("Resource UI (TextMeshPro)")]
    [SerializeField] private TMP_Text resourceInfoText;
    [SerializeField] private TMP_InputField resourceQtyInput;

    [Header("Bond UI (TextMeshPro)")]
    [SerializeField] private TMP_Text bondInfoText;
    [SerializeField] private TMP_InputField bondQtyInput;

    [Header("Quantity Sliders (任意)")]
    [SerializeField] private Slider stockQtySlider;
    [SerializeField] private Slider resourceQtySlider;
    [SerializeField] private Slider bondQtySlider;

    [Header("Feedback")]
    [SerializeField] private TMP_Text messageText;

    private MarketTab _currentTab = MarketTab.Stock;
    private int _selectedStockId = -1;
    private ResourceType _selectedResource = ResourceType.Wood;
    private int _selectedBondId = -1;

    private void Awake()
    {
        // スライダー ↔ InputField の双方向連動を登録
        BindSliderAndInput(stockQtySlider, stockQtyInput, isInteger: true);
        BindSliderAndInput(resourceQtySlider, resourceQtyInput, isInteger: false);
        BindSliderAndInput(bondQtySlider, bondQtyInput, isInteger: true);
    }

    private void OnEnable()
    {
        if (MarketManager.Instance != null)
        {
            MarketManager.Instance.OnMarketTick += RefreshCurrentTab;
        }
    }

    private void OnDisable()
    {
        if (MarketManager.Instance != null)
        {
            MarketManager.Instance.OnMarketTick -= RefreshCurrentTab;
        }
    }

    public void OpenWindow(MarketTab tab = MarketTab.Stock)
    {
        if (windowPanel != null) windowPanel.SetActive(true);
        SwitchTab(tab);
    }

    // Unityの Button.OnClick() から呼ぶための引数なし版
    public void OpenWindow()
    {
        OpenWindow(MarketTab.Stock);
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
        if (bondTabPanel != null) bondTabPanel.SetActive(tab == MarketTab.Bond);
        RefreshCurrentTab();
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
    }

    public void SelectBond(int bondId)
    {
        _selectedBondId = bondId;
        RefreshCurrentTab();
    }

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
            case MarketTab.Bond:
                RefreshBondInfo();
                break;
        }
    }

    private void RefreshStockInfo()
    {
        if (stockInfoText == null || StockMarketManager.Instance == null) return;

        if (_selectedStockId < 0 || !StockMarketManager.Instance.Stocks.TryGetValue(_selectedStockId, out Stock stock))
        {
            stockInfoText.text = "銘柄を選択してください";
            return;
        }

        string status = stock.IsTradable ? "取引可能" : "破壊済み（取引不可）";
        stockInfoText.text = $"{stock.Symbol} ({stock.Kind})\n価格: {stock.CurrentPrice:N2}\n状態: {status}";
    }

    private void RefreshResourceInfo()
    {
        if (resourceInfoText == null || EconomyManager.Instance == null) return;
        ResourceState state = EconomyManager.Instance.GetResourceState(_selectedResource);
        resourceInfoText.text = $"{_selectedResource}\n保有量: {state.amount:F1}\n市場価格: {state.marketPrice:N2}";
    }

    private void RefreshBondInfo()
    {
        if (bondInfoText == null || BondAndLoanManager.Instance == null) return;

        if (_selectedBondId < 0 || !BondAndLoanManager.Instance.Bonds.TryGetValue(_selectedBondId, out Bond bond))
        {
            bondInfoText.text = "債券を選択してください";
            return;
        }

        bondInfoText.text = $"{bond.Symbol} ({bond.Type})\n価格: {bond.CurrentPrice:N2}\n利率: {bond.CouponRate * 100:F1}%";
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

    private void BindSliderAndInput(Slider slider, TMP_InputField input, bool isInteger)
    {
        if (slider == null || input == null) return;

        // スライダー操作時 → InputField を更新
        slider.onValueChanged.AddListener(val =>
        {
            string text = isInteger ? Mathf.RoundToInt(val).ToString() : val.ToString("F1");
            input.SetTextWithoutNotify(text);
        });

        // InputField 入力完了時 → スライダーを更新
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
}