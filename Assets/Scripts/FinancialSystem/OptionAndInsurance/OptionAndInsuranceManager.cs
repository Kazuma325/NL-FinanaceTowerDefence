using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// C++ FinanceLibのC ABIラッパーDLLを後から接続するためのインターフェース
public interface IOptionPriceCalculator
{
    double CalculateOptionPrice(
        OptionType type,
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToExpiry);
}

// DLL接続前の暫定C#フォールバック（内在価値＋簡易時間価値）
public class FallbackOptionPriceCalculator : IOptionPriceCalculator
{
    public double CalculateOptionPrice(
        OptionType type,
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToExpiry)
    {
        double intrinsic = type == OptionType.Call
            ? Math.Max(0.0, spotPrice - strikePrice)
            : Math.Max(0.0, strikePrice - spotPrice);

        double timeValue = spotPrice * Math.Max(0.01, volatility) * Math.Sqrt(Math.Max(0.0, timeToExpiry)) * 0.4;
        return Math.Max(0.01, intrinsic + timeValue);
    }
}

public class OptionAndInsuranceManager : MonoBehaviour
{
    public static OptionAndInsuranceManager Instance { get; private set; }

    [Header("Pricing Settings (暫定)")]
    [SerializeField] private double riskFreeRate = 0.03;
    [SerializeField] private double defaultVolatility = 0.25;

    private readonly List<OptionContract> _options = new List<OptionContract>();
    private readonly List<InsuranceContract> _insurances = new List<InsuranceContract>();

    // Battle中に発生した未精算の保険金（Settlementで収入として受け取る）
    private double _pendingInsurancePayout = 0.0;

    private bool _isSubscribed = false;

    public IOptionPriceCalculator PriceCalculator { get; set; } = new FallbackOptionPriceCalculator();

    public IReadOnlyList<OptionContract> Options => _options;
    public IReadOnlyList<InsuranceContract> Insurances => _insurances;

    public event Action<OptionContract> OnOptionTraded;
    public event Action<InsuranceContract> OnInsurancePurchased;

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
            BattleManager.Instance.OnFacilityDamaged += HandleFacilityDamaged;
            BattleManager.Instance.OnFacilityDestroyed += HandleFacilityDestroyed;
        }
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnFacilityDamaged -= HandleFacilityDamaged;
            BattleManager.Instance.OnFacilityDestroyed -= HandleFacilityDestroyed;
        }
        _isSubscribed = false;
    }

    // --- オプション売買（Battle中は不可、Strategy Phaseのみ） ---

    public bool BuyOption(
        OptionUnderlyingType underlyingType,
        int underlyingId,
        OptionType type,
        double strikePrice,
        int expirationWave,
        int quantity)
    {
        if (quantity <= 0 || GameManager.Instance == null) return false;
        if (GameManager.Instance.State.currentPhase != GamePhase.Strategy) return false;
        if (GameManager.Instance.CurrentOverlay != OverlayState.None) return false;

        double spot = GetSpotPrice(underlyingType, underlyingId);
        int remainingWaves = Math.Max(1, expirationWave - GameManager.Instance.State.currentWave);
        double unitPrice = PriceCalculator.CalculateOptionPrice(type, spot, strikePrice, riskFreeRate, defaultVolatility, remainingWaves);
        double totalCost = unitPrice * quantity;

        if (GameManager.Instance.State.cash < totalCost) return false;

        GameManager.Instance.State.cash -= totalCost;
        int id = GameManager.Instance.State.IssueNextId();
        var contract = new OptionContract(id, underlyingType, underlyingId, type, strikePrice, expirationWave, quantity, unitPrice, true);
        _options.Add(contract);
        OnOptionTraded?.Invoke(contract);
        return true;
    }

    // --- 保険契約（Strategy Phaseのみ） ---

    public bool PurchaseInsurance(
        InsuranceType type,
        int targetFacilityId,
        double premium,
        double coverageAmount,
        double triggerRatio,
        int expirationWave,
        bool payOnceOnly = true)
    {
        if (GameManager.Instance == null) return false;
        if (GameManager.Instance.State.currentPhase != GamePhase.Strategy) return false;
        if (GameManager.Instance.CurrentOverlay != OverlayState.None) return false;
        if (GameManager.Instance.State.cash < premium) return false;

        GameManager.Instance.State.cash -= premium;
        int id = GameManager.Instance.State.IssueNextId();
        var contract = new InsuranceContract(id, type, targetFacilityId, premium, coverageAmount, triggerRatio, expirationWave, payOnceOnly);
        _insurances.Add(contract);
        OnInsurancePurchased?.Invoke(contract);
        return true;
    }

    // --- Battle中の保険トリガー監視 ---

    private void HandleFacilityDamaged(Facility facility, float damage)
    {
        if (facility == null || facility.MaxHp <= 0f) return;
        float hpRatio = facility.Hp / facility.MaxHp;

        for (int i = 0; i < _insurances.Count; i++)
        {
            var ins = _insurances[i];
            if (ins.IsExpired) continue;
            if (ins.PayOnceOnly && ins.TriggerCount > 0) continue;

            bool matchesTarget = ins.TargetFacilityId < 0 || ins.TargetFacilityId == facility.Id;
            if (!matchesTarget) continue;

            if (ins.Type == InsuranceType.BaseProtection && facility.Type == FacilityType.Base && hpRatio <= ins.TriggerRatio)
            {
                TriggerInsurance(ins);
            }
            else if (ins.Type == InsuranceType.MinorDamage && hpRatio <= ins.TriggerRatio)
            {
                TriggerInsurance(ins);
            }
        }
    }

    private void HandleFacilityDestroyed(Facility facility)
    {
        if (facility == null) return;

        for (int i = 0; i < _insurances.Count; i++)
        {
            var ins = _insurances[i];
            if (ins.IsExpired) continue;
            if (ins.PayOnceOnly && ins.TriggerCount > 0) continue;
            if (ins.Type != InsuranceType.FacilityRepair) continue;

            bool matchesTarget = ins.TargetFacilityId < 0 || ins.TargetFacilityId == facility.Id;
            if (matchesTarget)
            {
                TriggerInsurance(ins);
            }
        }
    }

    private void TriggerInsurance(InsuranceContract ins)
    {
        ins.TriggerCount++;
        _pendingInsurancePayout += ins.CoverageAmount;
    }

    // --- Settlement連携用の集計メソッド ---

    public double ConsumePendingInsurancePayout(int currentWave)
    {
        double payout = _pendingInsurancePayout;
        _pendingInsurancePayout = 0.0;

        for (int i = 0; i < _insurances.Count; i++)
        {
            if (_insurances[i].ExpirationWave <= currentWave)
            {
                _insurances[i].IsExpired = true;
            }
        }
        _insurances.RemoveAll(ins => ins.IsExpired);
        return payout;
    }

    public (double income, double expense) SettleExpiredOptions(int currentWave)
    {
        double totalIncome = 0.0;
        double totalExpense = 0.0;

        for (int i = 0; i < _options.Count; i++)
        {
            var opt = _options[i];
            if (opt.IsSettled || opt.ExpirationWave > currentWave) continue;

            double spot = GetSpotPrice(opt.UnderlyingType, opt.UnderlyingId);
            double payoff = opt.CalculateUnitPayoff(spot) * opt.Quantity;

            if (opt.IsLong) totalIncome += payoff;
            else totalExpense += payoff;

            opt.IsSettled = true;
        }

        _options.RemoveAll(opt => opt.IsSettled);
        return (totalIncome, totalExpense);
    }

    private double GetSpotPrice(OptionUnderlyingType type, int id)
    {
        switch (type)
        {
            case OptionUnderlyingType.BaseHp:
                return GameManager.Instance != null ? GameManager.Instance.State.baseHp : 0.0;

            case OptionUnderlyingType.Resource:
                if (EconomyManager.Instance != null)
                {
                    return EconomyManager.Instance.GetResourceState((ResourceType)id).marketPrice;
                }
                return 0.0;

            case OptionUnderlyingType.Manufacturer:
                if (StockMarketManager.Instance != null && StockMarketManager.Instance.Stocks.TryGetValue(id, out Stock stock))
                {
                    return stock.CurrentPrice;
                }
                return 0.0;

            default:
                return 0.0;
        }
    }
}