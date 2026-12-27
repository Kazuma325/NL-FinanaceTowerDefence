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

    public enum MarketSortKey
    {
        Default = 0,
        Symbol = 1,
        Price = 2,
        ChangePercent = 3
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

    [Header("Sort Options")]
    [SerializeField] private TMP_Dropdown sortDropdown;

    [Header("Trade Window Reference")]
    [SerializeField] private TradeWindowUI tradeWindow;

    private MarketTab _currentTab = MarketTab.Stock;
    private ChartTimeframe _currentTimeframe = ChartTimeframe.Last30;

    private MarketSortKey _currentSortKey = MarketSortKey.Default;
    private bool _sortAscending = false; // デフォルトは降順（価格・値上がり率が高い順）

    private readonly Dictionary<int, MarketChartCardUI> _stockCards = new Dictionary<int, MarketChartCardUI>();
    private readonly Dictionary<ResourceType, MarketChartCardUI> _resourceCards = new Dictionary<ResourceType, MarketChartCardUI>();
    private readonly Dictionary<int, MarketChartCardUI> _bondCards = new Dictionary<int, MarketChartCardUI>();

    private bool _isMarketSubscribed = false;
    private bool _isHistorySubscribed = false;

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
        if (_isMarketSubscribed && _isHistorySubscribed) return;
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
    }

    private void UnsubscribeEvents()
    {
        if (!_isMarketSubscribed && !_isHistorySubscribed) return;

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
    }

    private void HandleMarketTick()
    {
        if (windowPanel == null || !windowPanel.activeSelf) return;
        UpdateAllCards();
    }

    private void HandleHistoryUpdated()
    {
        if (windowPanel == null || !windowPanel.activeSelf) return;
        UpdateAllCards();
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

        // ×ボタンなどで直接閉じられた場合、モードバーが Market のままなら Default に戻す
        if (ModeBarUI.Instance != null && ModeBarUI.Instance.CurrentMode == UIMode.Market)
        {
            ModeBarUI.Instance.SetMode(UIMode.Default);
        }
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

        UpdateAllCards();
    }

    // 期間切替ボタンの OnClick() に接続 (0:Last30, 1:CurrentWave, 2:Last3Waves, 3:All)
    public void SetTimeframe(int timeframeIndex)
    {
        _currentTimeframe = (ChartTimeframe)Mathf.Clamp(timeframeIndex, 0, 3);
        UpdateAllCards();
    }

    // --- ソート機能 ---
    // UIの Dropdown や Button の OnClick() から呼ぶ用
    public void SetSortKey(int sortKeyIndex)
    {
        _currentSortKey = (MarketSortKey)Mathf.Clamp(sortDropdown.value, 0, 3);
        ApplySortToCurrentTab();
    }

    // 昇順・降順トグルボタン用
    public void ToggleSortOrder()
    {
        _sortAscending = !_sortAscending;
        ApplySortToCurrentTab();
    }

    private void ApplySortToCurrentTab()
    {
        switch (_currentTab)
        {
            case MarketTab.Stock:
                ApplySort(_stockCards.Values);
                break;
            case MarketTab.Resource:
                ApplySort(_resourceCards.Values);
                break;
            case MarketTab.BondAndLoan:
                ApplySort(_bondCards.Values);
                break;
        }
    }

    private void ApplySort(IEnumerable<MarketChartCardUI> cards)
    {
        if (_currentSortKey == MarketSortKey.Default) return;

        var list = new List<MarketChartCardUI>(cards);
        list.Sort((a, b) =>
        {
            int cmp = 0;
            switch (_currentSortKey)
            {
                case MarketSortKey.Symbol:
                    cmp = string.Compare(a.Symbol, b.Symbol, StringComparison.Ordinal);
                    break;
                case MarketSortKey.Price:
                    cmp = a.CurrentPrice.CompareTo(b.CurrentPrice);
                    break;
                case MarketSortKey.ChangePercent:
                    cmp = a.ChangePercent.CompareTo(b.ChangePercent);
                    break;
            }
            return _sortAscending ? cmp : -cmp;
        });

        for (int i = 0; i < list.Count; i++)
        {
            list[i].transform.SetSiblingIndex(i);
        }
        Debug.Log($"Applied sort: {_currentSortKey}, Ascending: {_sortAscending}, Count: {list.Count}");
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

            MarketChartCardUI card = Instantiate(chartCardPrefab, stockListContainer);
            int capturedId = s.Id;
            card.Setup(s.Symbol, () => tradeWindow?.OpenStock(capturedId));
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
            card.Setup(type.ToString(), () => tradeWindow?.OpenResource(capturedType));
            _resourceCards[type] = card;
        }
    }

    private void BuildBondCards()
    {
        Debug.Log("Building bond cards...");
        if (bondListContainer == null || chartCardPrefab == null || BondAndLoanManager.Instance == null) return;
        Debug.Log($"Building bond cards. Bond count: {BondAndLoanManager.Instance.Bonds.Count}");
        ClearContainer(bondListContainer);
        _bondCards.Clear();

        foreach (var kv in BondAndLoanManager.Instance.Bonds)
        {
            Bond b = kv.Value;

            MarketChartCardUI card = Instantiate(chartCardPrefab, bondListContainer);
            int capturedId = b.Id;
            card.Setup(b.Symbol, () => tradeWindow?.OpenBond(capturedId));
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

        ApplySortToCurrentTab();
    }

    private void ClearContainer(Transform container)
    {
        for (int i = container.childCount - 1; i >= 0; i--)
        {
            Destroy(container.GetChild(i).gameObject);
        }
    }
}