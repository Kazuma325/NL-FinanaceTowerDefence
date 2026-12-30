using System;
using System.Collections.Generic;
using UnityEngine;

public class MarketManager : MonoBehaviour
{
    public static MarketManager Instance { get; private set; }

    [Header("Update Settings")]
    [SerializeField] private float marketUpdateInterval = 1.0f; // 約1秒ごと
    [SerializeField] private double baseStockVolatility = 0.015;  // 真の価格に対する通常ノイズ幅
    [SerializeField] private double baseResourceVolatility = 0.01;
    [SerializeField] private double maxShockSigma = 2.5;          // t分布の極端なスパイクを抑制

    [Header("Fair Value / HP Risk Settings (平均回帰・期待値モデル)")]
    [SerializeField] private double hpRiskExponent = 0.8;         // 低いほど終盤で急落、高いほど序盤から下落
    [SerializeField] private double meanReversionSpeed = 0.35;    // 1秒ごとに真の価格との差をどれだけ埋めるか
    [SerializeField] private double lowHpVolatilityBoost = 3.0;   // HP0付近でボラティリティが最大(1+3)=4倍になる

    [Header("Event Impact Weights")]
    [SerializeField] private double killPerformanceBoost = 0.015;     // 敵撃破による基礎価値倍率の上昇
    [SerializeField] private double killStockImpact = 0.02;           // 敵撃破時の即時プラス寄与
    [SerializeField] private double killResourceSupplyDrop = -0.005;  // 撃破によるスクラップ供給増→資源価格低下
    [SerializeField] private double damageStockDropPerRatio = -0.35;  // 損傷率に応じた即時下落
    [SerializeField] private double damageToCompanyRatio = 0.4;       // 本社株への波及割合

    [Header("Subtle Fair Value Factors (控えめな補正)")]
    [SerializeField] private double referenceDps = 20.0;             // 基準DPS（これと同じなら係数1.0）
    [SerializeField] private double dpsFactorWeight = 0.08;          // DPS差が基礎価値に与える重み
    [SerializeField] private double targetLowHpBonus = 0.05;         // 瀕死の敵を狙っている時の期待値ボーナス
    [SerializeField] private double targetContestedPenalty = 0.02;   // 同じ敵を狙う他施設1つあたりの期待値ペナルティ

    [Header("Subtle Volatility Factors (控えめな補正)")]
    [SerializeField] private double distanceVolMaxBoost = 0.35;      // 基地から遠いほど増える変動幅の上限
    [SerializeField] private double maxDistanceForVol = 15.0;        // 最大倍率に到達する距離
    [SerializeField] private double targetLowHpVolBoost = 0.3;       // 瀕死の敵を狙っている時の変動幅アップ

    // 乱数分布（後から設定・テストで正規分布と切り替え可能）
    public IMarketRandomDistribution RandomDistribution { get; set; } = new StudentTDistribution(4.0);

    // 同一更新間隔内のイベント集約用バッファ
    private readonly Dictionary<int, double> _pendingStockImpacts = new Dictionary<int, double>();
    private double _pendingResourceSupplyImpact = 0.0;
    private double _timer = 0.0;

    // FinanceNative 用：銘柄ごとの直近リターン履歴
    private readonly Dictionary<int, Queue<double>> _stockReturnHistory = new Dictionary<int, Queue<double>>();
    private const int MaxReturnHistoryCount = 30;

    private bool _isSubscribed = false;

    // UI側が購読する市場更新通知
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
                // 真の価格（基礎価値）自体を少し引き上げつつ、即時プラス寄与も入れる
                facilityStock.AddPerformance(killPerformanceBoost);
                AddPendingStockImpact(facilityStock.Id, killStockImpact);
            }
        }

        // 敵撃破による将来の資源供給増加を織り込む
        _pendingResourceSupplyImpact += killResourceSupplyDrop;
    }

    private void HandleFacilityDamaged(Facility facility, float damage)
    {
        if (facility == null || facility.MaxHp <= 0f || StockMarketManager.Instance == null) return;

        double damageRatio = Mathf.Clamp01(damage / facility.MaxHp);
        double impact = damageRatio * damageStockDropPerRatio;

        // 1. 個別施設株への反映
        Stock facilityStock = StockMarketManager.Instance.GetStockByFacilityId(facility.Id);
        if (facilityStock != null)
        {
            AddPendingStockImpact(facilityStock.Id, impact);
        }

        // 2. 基地がダメージを受けた場合は全企業株へ波及
        if (facility.Type == FacilityType.Base)
        {
            foreach (var kv in StockMarketManager.Instance.Stocks)
            {
                if (kv.Value.Kind == StockKind.Manufacturer && kv.Value.IsTradable)
                {
                    AddPendingStockImpact(kv.Key, impact * damageToCompanyRatio);
                }
            }
        }
        // 3. 通常施設がダメージを受けた場合は所属会社（本社）株にも波及
        else if (CompanyManager.Instance != null)
        {
            foreach (var kv in CompanyManager.Instance.Companies)
            {
                Company comp = kv.Value;
                if (comp.StockId >= 0 && comp.OwnedFacilityIds != null && comp.OwnedFacilityIds.Contains(facility.Id))
                {
                    AddPendingStockImpact(comp.StockId, impact * damageToCompanyRatio);
                }
            }
        }
    }

    private void AddPendingStockImpact(int stockId, double impact)
    {
        if (_pendingStockImpacts.ContainsKey(stockId))
            _pendingStockImpacts[stockId] += impact;
        else
            _pendingStockImpacts[stockId] = impact;
    }

    // --- 約1秒ごとの市場更新処理 ---

    public void TickMarket()
    {
        UpdateStocks();
        UpdateResources();
        UpdateBonds();

        _pendingStockImpacts.Clear();
        _pendingResourceSupplyImpact = 0.0;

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
            if (!stock.IsTradable) continue;

            // 1. 真の価格（期待値）とボラティリティ倍率を計算
            double fairPrice = stock.InitialPrice * stock.PerformanceMultiplier;
            double volMultiplier = 1.0;

            if (stock.Kind == StockKind.Facility && BattleManager.Instance != null)
            {
                Facility facility = FindAliveFacility(stock.LinkedFacilityId);
                if (facility != null && facility.MaxHp > 0f)
                {
                    double hpRatio = Math.Clamp(facility.Hp / facility.MaxHp, 0.0, 1.0);
                    double survivalFactor = Math.Pow(hpRatio, hpRiskExponent);

                    // --- A. 期待値（fairPrice）への控えめな補正 ---
                    double subtleFairMultiplier = 1.0;

                    // 1. 施設の攻撃力・攻撃間隔（DPS）
                    if (facility.AttackInterval > 0f)
                    {
                        double dps = facility.AttackDamage / facility.AttackInterval;
                        double dpsRatio = (dps - referenceDps) / Math.Max(referenceDps, 1.0);
                        subtleFairMultiplier += Math.Clamp(dpsRatio * dpsFactorWeight, -0.10, 0.15);
                    }

                    // 2. ターゲット中の敵の残りHP & 他施設との競合
                    // ※ Facility に CurrentTarget（現在狙っている Enemy）があれば参照
                    Enemy target = facility.CurrentTarget;
                    if (target != null && target.IsAlive && target.MaxHp > 0f)
                    {
                        double enemyHpRatio = Math.Clamp(target.Hp / target.MaxHp, 0.0, 1.0);
                        // 敵のHPが低いほど「撃破期待」でわずかにプラス
                        subtleFairMultiplier += (1.0 - enemyHpRatio) * targetLowHpBonus;

                        // 同じ敵を狙っている他施設の数を数えて、戦果の奪い合いペナルティを少し入れる
                        int competingCount = CountOtherFacilitiesTargeting(facility.Id, target);
                        subtleFairMultiplier -= Math.Min(competingCount, 3) * targetContestedPenalty;
                    }

                    fairPrice = stock.InitialPrice * stock.PerformanceMultiplier * survivalFactor * Math.Max(0.7, subtleFairMultiplier);

                    // --- B. 変動幅（volMultiplier）への控えめな補正 ---
                    volMultiplier = 1.0 + (1.0 - hpRatio) * lowHpVolatilityBoost;

                    // 3. 中央基地からの距離
                    Facility baseFacility = FindBaseFacility();
                    if (baseFacility != null)
                    {
                        float dist = Vector2.Distance(facility.Position, baseFacility.Position);
                        double distRatio = Math.Clamp(dist / maxDistanceForVol, 0.0, 1.0);
                        volMultiplier += distRatio * distanceVolMaxBoost;
                    }

                    // 4. 攻撃対象の敵の残りHP（倒せるかどうかの瀬戸際）
                    if (target != null && target.IsAlive && target.MaxHp > 0f)
                    {
                        double enemyHpRatio = Math.Clamp(target.Hp / target.MaxHp, 0.0, 1.0);
                        volMultiplier += (1.0 - enemyHpRatio) * targetLowHpVolBoost;
                    }
                }
            }

            // 2. 真の価格への平均回帰（被弾で下落、修理でHPが戻れば自動で急回復）
            double meanReversion = (fairPrice - stock.CurrentPrice) * meanReversionSpeed;

            // 3. 真の価格基準のノイズ＆イベントインパクト
            double clampedSample = Math.Clamp(RandomDistribution.Sample(), -maxShockSigma, maxShockSigma);
            double priceScale = Math.Max(fairPrice, 0.1);
            double noise = clampedSample * baseStockVolatility * volMultiplier * priceScale;
            double eventImpact = (_pendingStockImpacts.TryGetValue(stock.Id, out double imp) ? imp : 0.0) * priceScale;

            // 4. 新しい価格（0円付近まで滑らかに下がれるように下限を 0.01 に設定）
            double oldPrice = stock.CurrentPrice;
            double newPrice = Math.Max(0.01, oldPrice + meanReversion + eventImpact + noise);

            double returnRate = oldPrice > 1e-6 ? (newPrice - oldPrice) / oldPrice : 0.0;
            stock.SetPrice(newPrice);
            RecordStockReturn(stock.Id, returnRate);
        }
    }

    private void UpdateResources()
    {
        if (EconomyManager.Instance == null) return;

        foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
        {
            ResourceState state = EconomyManager.Instance.GetResourceState(type);
            double clampedSample = Math.Clamp(RandomDistribution.Sample(), -maxShockSigma, maxShockSigma);
            double shock = clampedSample * baseResourceVolatility;
            double returnRate = Math.Clamp(_pendingResourceSupplyImpact + shock, -0.30, 0.30);

            state.SetPrice(Math.Max(0.1, state.marketPrice * (1.0 + returnRate)));
        }
    }

    private void UpdateBonds()
    {
        if (BondAndLoanManager.Instance == null || GameManager.Instance == null) return;

        int currentWave = GameManager.Instance.State.currentWave;
        double baseHpRatio = GameManager.Instance.State.baseMaxHp > 0f
            ? Math.Clamp(GameManager.Instance.State.baseHp / GameManager.Instance.State.baseMaxHp, 0.0, 1.0)
            : 0.0;

        double creditSpread = (1.0 - baseHpRatio) * 0.15;

        foreach (var kv in BondAndLoanManager.Instance.Bonds)
        {
            Bond bond = kv.Value;
            if (bond.IsDefaulted) continue;

            double spread = bond.IssuerType == BondIssuerType.Government ? 0.0 : creditSpread;
            BondAndLoanManager.Instance.UpdateBondPrice(bond.Id, spread, currentWave);
        }
    }

    private Facility FindAliveFacility(int facilityId)
    {
        if (BattleManager.Instance == null) return null;
        for (int i = 0; i < BattleManager.Instance.Facilities.Count; i++)
        {
            var f = BattleManager.Instance.Facilities[i];
            if (f.Id == facilityId && f.IsAlive) return f;
        }
        return null;
    }

    private void RecordStockReturn(int stockId, double returnRate)
    {
        if (!_stockReturnHistory.TryGetValue(stockId, out var queue))
        {
            queue = new Queue<double>();
            _stockReturnHistory[stockId] = queue;
        }
        queue.Enqueue(returnRate);
        while (queue.Count > MaxReturnHistoryCount)
        {
            queue.Dequeue();
        }
    }

    // ★ FinanceNative による年率換算ボラティリティ取得（オプション価格計算用）
    public double GetAnnualizedVolatility(int stockId, double fallback = 0.25)
    {
        if (!_stockReturnHistory.TryGetValue(stockId, out var queue) || queue.Count < 3)
            return fallback;

        double[] returns = queue.ToArray();
        return FinanceLibAdapter.CalcVolatility(returns, periodsPerYear: 30, fallback: fallback);
    }

    private int CountOtherFacilitiesTargeting(int selfFacilityId, Enemy target)
    {
        if (BattleManager.Instance == null || target == null) return 0;
        int count = 0;
        for (int i = 0; i < BattleManager.Instance.Facilities.Count; i++)
        {
            var f = BattleManager.Instance.Facilities[i];
            if (f != null && f.IsAlive && f.Id != selfFacilityId && f.CurrentTarget == target)
            {
                count++;
            }
        }
        return count;
    }

    private Facility FindBaseFacility()
    {
        if (BattleManager.Instance == null) return null;
        for (int i = 0; i < BattleManager.Instance.Facilities.Count; i++)
        {
            var f = BattleManager.Instance.Facilities[i];
            if (f != null && f.IsAlive && f.Type == FacilityType.Base)
                return f;
        }
        return null;
    }
}