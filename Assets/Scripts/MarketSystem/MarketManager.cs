using System;
using System.Collections.Generic;
using UnityEngine;

public class MarketManager : MonoBehaviour
{
    public static MarketManager Instance { get; private set; }

    [Header("Update Settings (暫定)")]
    [SerializeField] private float marketUpdateInterval = 1.0f; // 約1秒ごと
    [SerializeField] private double baseStockVolatility = 0.02;
    [SerializeField] private double baseResourceVolatility = 0.015;

    [Header("Event Impact Weights (暫定)")]
    [SerializeField] private double killStockBoost = 0.03;      // 敵撃破による施設株へのプラス寄与
    [SerializeField] private double killResourceSupplyDrop = -0.005; // 撃破によるスクラップ供給増→資源価格低下
    [SerializeField] private double damageStockDropPerRatio = -0.05; // 損傷率に応じた株価下落

    // 乱数分布（後から設定・テストで正規分布と切り替え可能）
    public IMarketRandomDistribution RandomDistribution { get; set; } = new StudentTDistribution(4.0);

    // 同一フレーム・更新間隔内のイベント集約用バッファ
    private readonly Dictionary<int, double> _pendingStockImpacts = new Dictionary<int, double>();
    private double _pendingResourceSupplyImpact = 0.0;
    private double _timer = 0.0;

    private bool _isSubscribed = false;

    // UI側が購読する市場更新通知（UI更新頻度0.2〜0.5秒と分離可能）
    public event Action OnMarketTick;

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
            BattleManager.Instance.OnEnemyKilled += HandleEnemyKilled;
            BattleManager.Instance.OnFacilityDamaged += HandleFacilityDamaged;
            _isSubscribed = true;
        }
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnEnemyKilled -= HandleEnemyKilled;
            BattleManager.Instance.OnFacilityDamaged -= HandleFacilityDamaged;
        }
        _isSubscribed = false;
    }

    private void Update()
    {
        // Strategy Phase中は時間経過による市場価格変動なし
        if (GameManager.Instance == null || GameManager.Instance.State.currentPhase != GamePhase.Battle)
            return;

        _timer += Time.deltaTime;
        if (_timer >= marketUpdateInterval)
        {
            _timer -= marketUpdateInterval;
            TickMarket();
        }
    }

    // --- Battleイベントの集約 ---

    private void HandleEnemyKilled(Enemy enemy, Facility killer)
    {
        if (killer != null && StockMarketManager.Instance != null)
        {
            Stock facilityStock = StockMarketManager.Instance.GetStockByFacilityId(killer.Id);
            if (facilityStock != null)
            {
                AddPendingStockImpact(facilityStock.Id, killStockBoost);
            }
        }

        // 敵撃破による将来の資源供給増加を織り込む
        _pendingResourceSupplyImpact += killResourceSupplyDrop;
    }

    private void HandleFacilityDamaged(Facility facility, float damage)
    {
        if (facility == null || facility.MaxHp <= 0f || StockMarketManager.Instance == null) return;

        Stock facilityStock = StockMarketManager.Instance.GetStockByFacilityId(facility.Id);
        if (facilityStock == null) return;

        double damageRatio = damage / facility.MaxHp;
        AddPendingStockImpact(facilityStock.Id, damageRatio * damageStockDropPerRatio);
    }

    private void AddPendingStockImpact(int stockId, double impact)
    {
        if (_pendingStockImpacts.ContainsKey(stockId))
        {
            _pendingStockImpacts[stockId] += impact;
        }
        else
        {
            _pendingStockImpacts[stockId] = impact;
        }
    }

    // --- 約1秒ごとの市場更新処理 ---

    public void TickMarket()
    {
        UpdateStocks();
        UpdateResources();
        UpdateBonds();

        // 集約バッファをクリア
        _pendingStockImpacts.Clear();
        _pendingResourceSupplyImpact = 0.0;

        // 価格更新後の強制決済判定（証拠金維持率100%未満）
        if (StockMarketManager.Instance != null)
        {
            StockMarketManager.Instance.CheckAndExecuteForcedLiquidation();
        }

        OnMarketTick?.Invoke();
    }

    private void UpdateStocks()
    {
        if (StockMarketManager.Instance == null) return;

        foreach (var kv in StockMarketManager.Instance.Stocks)
        {
            Stock stock = kv.Value;
            if (!stock.IsTradable) continue; // 破壊済み施設株式は0のまま更新しない

            double eventImpact = _pendingStockImpacts.TryGetValue(stock.Id, out double imp) ? imp : 0.0;
            double shock = RandomDistribution.Sample() * baseStockVolatility;

            double returnRate = Math.Max(-0.95, eventImpact + shock); // 1回で負にならないようガード
            stock.SetPrice(stock.CurrentPrice * (1.0 + returnRate));
        }
    }

    private void UpdateResources()
    {
        if (EconomyManager.Instance == null) return;

        foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
        {
            ResourceState state = EconomyManager.Instance.GetResourceState(type);
            double shock = RandomDistribution.Sample() * baseResourceVolatility;
            double returnRate = Math.Max(-0.95, _pendingResourceSupplyImpact + shock);

            state.SetPrice(state.marketPrice * (1.0 + returnRate));
        }
    }

    private void UpdateBonds()
    {
        if (BondAndLoanManager.Instance == null || GameManager.Instance == null) return;

        int currentWave = GameManager.Instance.State.currentWave;
        double baseHpRatio = GameManager.Instance.State.baseMaxHp > 0f
            ? Math.Clamp(GameManager.Instance.State.baseHp / GameManager.Instance.State.baseMaxHp, 0.0, 1.0)
            : 0.0;

        // 基地HPが低下するほど信用スプレッドが上昇する暫定モデル
        double creditSpread = (1.0 - baseHpRatio) * 0.15;

        foreach (var kv in BondAndLoanManager.Instance.Bonds)
        {
            Bond bond = kv.Value;
            if (bond.IsDefaulted) continue;

            double spread = bond.IssuerType == BondIssuerType.Government ? 0.0 : creditSpread;
            BondAndLoanManager.Instance.UpdateBondPrice(bond.Id, spread, currentWave);
        }
    }
}