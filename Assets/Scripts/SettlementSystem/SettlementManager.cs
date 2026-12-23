using System;
using System.Collections.Generic;
using UnityEngine;

public class SettlementManager : MonoBehaviour
{
    public static SettlementManager Instance { get; private set; }

    [Header("Kill Income Settings (暫定)")]
    [SerializeField] private double cashPerEnemyKill = 10.0;

    private double _pendingEnemyKillCash = 0.0;
    private bool _hasSettledForCurrentOverlay = false;
    private bool _isSubscribed = false;

    public SettlementReport LastReport { get; private set; }

    // UIが購読するイベント
    public event Action<SettlementReport> OnSettlementCompleted;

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
        }
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnOverlayChanged += HandleOverlayChanged;
        }
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnEnemyKilled -= HandleEnemyKilled;
        }
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnOverlayChanged -= HandleOverlayChanged;
        }
        _isSubscribed = false;
    }

    private void HandleEnemyKilled(Enemy enemy, Facility killer)
    {
        // 敵撃破による売却益などの現金収入はSettlementでまとめて計上
        _pendingEnemyKillCash += cashPerEnemyKill;
    }

    private void HandleOverlayChanged(OverlayState overlay)
    {
        if (overlay == OverlayState.Settlement && !_hasSettledForCurrentOverlay)
        {
            _hasSettledForCurrentOverlay = true;
            ExecuteSettlement();
        }
        else if (overlay != OverlayState.Settlement)
        {
            _hasSettledForCurrentOverlay = false;
        }
    }

    // 1回のBattleにつき1回だけ実行
    public SettlementReport ExecuteSettlement()
    {
        var report = new SettlementReport
        {
            Wave = GameManager.Instance != null ? GameManager.Instance.State.currentWave : 1
        };

        // --- 1. 収入処理 ---
        if (BondAndLoanManager.Instance != null)
        {
            report.BondCouponIncome = BondAndLoanManager.Instance.CalculateTotalBondCouponIncome();
            report.BondRedemptionIncome = BondAndLoanManager.Instance.RedeemMaturedBonds(report.Wave);
        }

        if (OptionAndInsuranceManager.Instance != null)
        {
            report.InsuranceIncome = OptionAndInsuranceManager.Instance.ConsumePendingInsurancePayout(report.Wave);
            var (optIn, optOut) = OptionAndInsuranceManager.Instance.SettleExpiredOptions(report.Wave);
            report.OptionIncome = optIn;
            report.OptionExpense = optOut;
        }

        report.EnemyKillCashIncome = _pendingEnemyKillCash;
        _pendingEnemyKillCash = 0.0;

        // 資源生産（Settlement時点の生産施設HPを参照）
        if (EconomyManager.Instance != null && BattleManager.Instance != null)
        {
            report.GainedResources = EconomyManager.Instance.CalculateAndApplyProduction(BattleManager.Instance.Facilities);
        }

        // --- 2. 支出処理 ---
        if (BondAndLoanManager.Instance != null)
        {
            var (principal, interest) = BondAndLoanManager.Instance.ProcessLoanRepayments();
            report.LoanPrincipalRepayment = principal;
            report.LoanInterestRepayment = interest;
        }

        // --- 3. 現金へ反映 ---
        if (GameManager.Instance != null)
        {
            GameManager.Instance.State.cash += report.NetCashFlow;
            report.CashAfterSettlement = GameManager.Instance.State.cash;
            report.CashShortfall = report.CashAfterSettlement < 0.0 ? -report.CashAfterSettlement : 0.0;
        }

        // --- 4. 含み損益の集計（実現損益と区別） ---
        CalculateUnrealizedPnL(report);

        LastReport = report;
        OnSettlementCompleted?.Invoke(report);
        return report;
    }

    private void CalculateUnrealizedPnL(SettlementReport report)
    {
        double stockUnrealized = 0.0;
        if (StockMarketManager.Instance != null)
        {
            foreach (var pos in StockMarketManager.Instance.Positions)
            {
                if (StockMarketManager.Instance.Stocks.TryGetValue(pos.StockId, out Stock stock))
                {
                    stockUnrealized += pos.GetUnrealizedPnL(stock.CurrentPrice);
                }
            }
        }
        report.UnrealizedStockPnL = stockUnrealized;

        double bondUnrealized = 0.0;
        if (BondAndLoanManager.Instance != null)
        {
            foreach (var holding in BondAndLoanManager.Instance.Holdings.Values)
            {
                if (BondAndLoanManager.Instance.Bonds.TryGetValue(holding.BondId, out Bond bond))
                {
                    bondUnrealized += (bond.CurrentPrice - holding.AverageEntryPrice) * holding.Quantity;
                }
            }
        }
        report.UnrealizedBondPnL = bondUnrealized;
    }

    // --- 資金不足補填用の例外売却（Settlement画面から呼ぶ） ---

    public bool LiquidateStockSpot(int positionId, int quantity)
    {
        if (StockMarketManager.Instance == null) return false;
        bool ok = StockMarketManager.Instance.SellSpot(positionId, quantity);
        if (ok) UpdateShortfallAfterLiquidation();
        return ok;
    }

    public bool LiquidateResource(ResourceType type, float amount)
    {
        if (EconomyManager.Instance == null) return false;
        bool ok = EconomyManager.Instance.SellResource(type, amount);
        if (ok) UpdateShortfallAfterLiquidation();
        return ok;
    }

    public bool LiquidateBond(int bondId, int quantity)
    {
        if (BondAndLoanManager.Instance == null) return false;
        bool ok = BondAndLoanManager.Instance.SellBond(bondId, quantity, isSettlementLiquidation: true);
        if (ok) UpdateShortfallAfterLiquidation();
        return ok;
    }

    private void UpdateShortfallAfterLiquidation()
    {
        if (LastReport == null || GameManager.Instance == null) return;
        LastReport.CashAfterSettlement = GameManager.Instance.State.cash;
        LastReport.CashShortfall = LastReport.CashAfterSettlement < 0.0 ? -LastReport.CashAfterSettlement : 0.0;
    }

    // Settlement画面の「閉じる／次へ」ボタンから呼ぶ
    public void ConfirmAndCloseSettlement()
    {
        if (GameManager.Instance == null) return;

        // 資産売却後も現金がマイナスのままならGame Over
        bool isGameOver = GameManager.Instance.State.cash < 0.0;
        GameManager.Instance.CloseSettlement(isGameOver);
    }
}