using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// C++ FinanceLibのC ABIラッパーDLLを後から接続するためのインターフェース
public interface IBondPriceCalculator
{
    double CalculateFixedMaturityBondPrice(double faceValue, double couponRate, double discountRate, int remainingWaves);
    double CalculatePerpetualBondPrice(double faceValue, double couponRate, double discountRate);
}

// ★ 追加：FinanceNative（C++ DLL）を使用する計算クラス
public class FinanceLibBondPriceCalculator : IBondPriceCalculator
{
    public double CalculateFixedMaturityBondPrice(double faceValue, double couponRate, double discountRate, int remainingWaves)
    {
        double r = Math.Max(0.001, discountRate);
        ulong periods = (ulong)Math.Max(1, remainingWaves);

        var err = FinanceNative.CalculateBondPrice(
            faceValue,
            couponRate,
            r,
            periods,
            paymentsPerYear: 1, // 1 Wave = 1 期間として扱う
            out double result);

        if (err == FinanceErrorCode.Success && !double.IsNaN(result) && !double.IsInfinity(result))
        {
            return result;
        }

        // 万が一エラーが出た場合のフォールバック
        return new FallbackBondPriceCalculator().CalculateFixedMaturityBondPrice(faceValue, couponRate, discountRate, remainingWaves);
    }

    public double CalculatePerpetualBondPrice(double faceValue, double couponRate, double discountRate)
    {
        double r = Math.Max(0.001, discountRate);

        // 永久債は FinanceNative の永久年金現在価値を使用
        double annualCoupon = faceValue * couponRate;
        var err = FinanceNative.CalculatePerpetuityPresentValue(annualCoupon, r, out double result);

        if (err == FinanceErrorCode.Success && !double.IsNaN(result) && !double.IsInfinity(result))
        {
            return result;
        }

        return new FallbackBondPriceCalculator().CalculatePerpetualBondPrice(faceValue, couponRate, discountRate);
    }
}

// DLL接続前の暫定C#フォールバック（割引率が正になるようガード）
public class FallbackBondPriceCalculator : IBondPriceCalculator
{
    public double CalculateFixedMaturityBondPrice(double faceValue, double couponRate, double discountRate, int remainingWaves)
    {
        double r = Math.Max(0.001, discountRate);
        double coupon = faceValue * couponRate;
        double price = 0.0;

        for (int t = 1; t <= Math.Max(1, remainingWaves); t++)
        {
            price += coupon / Math.Pow(1.0 + r, t);
        }
        price += faceValue / Math.Pow(1.0 + r, Math.Max(1, remainingWaves));
        return price;
    }

    public double CalculatePerpetualBondPrice(double faceValue, double couponRate, double discountRate)
    {
        double r = Math.Max(0.001, discountRate); // 確定方針：割引率は正
        return (faceValue * couponRate) / r;
    }
}

public class BondAndLoanManager : MonoBehaviour
{
    public static BondAndLoanManager Instance { get; private set; }

    [Header("Settings (暫定)")]
    [SerializeField] private double baseGovernmentRate = 0.03; // 中央政府債の基準利率（3%）
    [SerializeField] private double loanSpreadOverGov = 0.05;  // ローン金利上乗せ（仮）
    [SerializeField] private double baseLoanLimitPerWave = 500.0;

    [Header("Company Bond Default Settings")]
    [SerializeField] private double defaultCompanyBondFaceValue = 1000.0;
    [SerializeField] private double defaultCompanyBondCouponRate = 0.05; // 5%
    [SerializeField] private int defaultCompanyBondMaturityWaves = 5;    // 5ウェーブ満期

    private readonly Dictionary<int, Bond> _bonds = new Dictionary<int, Bond>();
    private readonly Dictionary<int, BondHolding> _holdings = new Dictionary<int, BondHolding>();
    private readonly List<LoanContract> _activeLoans = new List<LoanContract>();

    public IBondPriceCalculator PriceCalculator { get; set; } = new FallbackBondPriceCalculator();

    public IReadOnlyDictionary<int, Bond> Bonds => _bonds;
    public IReadOnlyDictionary<int, BondHolding> Holdings => _holdings;
    public IReadOnlyList<LoanContract> ActiveLoans => _activeLoans;

    public event Action<int> OnBondUpdated;
    public event Action<LoanContract> OnLoanBorrowed;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // ★ FinanceNative を使用するように設定
        PriceCalculator = new FinanceLibBondPriceCalculator();
    }

    // --- 債券登録・価格更新 ---

    public Bond RegisterBond(Bond bond)
    {
        Debug.Assert(bond != null, "Bond cannot be null when registering.");
        if (bond == null) return null;
        Debug.Assert(!_bonds.ContainsKey(bond.Id), $"Bond with ID {bond.Id} is already registered.");
        _bonds[bond.Id] = bond;
        OnBondUpdated?.Invoke(bond.Id);
        return bond;
    }

    // 本社建設時などに呼び出して、その会社の社債を市場へ登録する
    public Bond IssueCompanyBond(Company company)
    {
        if (company == null || GameManager.Instance == null) return null;

        int bondId = GameManager.Instance.State.IssueNextId();
        int currentWave = GameManager.Instance.State.currentWave;
        string bondSymbol = $"{company.CompanyId}-BOND";

        var bond = new Bond(
            bondId,
            bondSymbol,
            BondIssuerType.Manufacturer,
            -1, // 必要に応じて会社の数値IDなどを紐づけ
            BondType.FixedMaturity,
            defaultCompanyBondFaceValue,
            defaultCompanyBondCouponRate,
            currentWave + defaultCompanyBondMaturityWaves
        );

        RegisterBond(bond);
        UpdateBondPrice(bondId, company.CreditSpread, currentWave);
        return bond;
    }

    // 確定仕様：企業債割引率 = 中央政府債利率 + 信用スプレッド
    public void UpdateBondPrice(int bondId, double creditSpread, int currentWave)
    {
        if (!_bonds.TryGetValue(bondId, out Bond bond) || bond.IsDefaulted) return;

        double discountRate = baseGovernmentRate + Math.Max(0.0, creditSpread);
        double newPrice;

        if (bond.Type == BondType.Perpetual)
        {
            newPrice = PriceCalculator.CalculatePerpetualBondPrice(bond.FaceValue, bond.CouponRate, discountRate);
        }
        else
        {
            int remainingWaves = Math.Max(1, bond.MaturityWave - currentWave);
            newPrice = PriceCalculator.CalculateFixedMaturityBondPrice(bond.FaceValue, bond.CouponRate, discountRate, remainingWaves);
        }

        bond.UpdatePricing(newPrice, creditSpread);
        OnBondUpdated?.Invoke(bondId);
    }

    // --- 債券売買（Battle中は通常売買不可、Settlementの補填売却は例外許可） ---

    public bool BuyBond(int bondId, int quantity)
    {
        if (quantity <= 0 || GameManager.Instance == null) return false;
        if (GameManager.Instance.State.currentPhase != GamePhase.Strategy) return false;
        if (GameManager.Instance.CurrentOverlay != OverlayState.None) return false;

        if (!_bonds.TryGetValue(bondId, out Bond bond) || bond.IsDefaulted) return false;

        double totalCost = bond.CurrentPrice * quantity;
        if (GameManager.Instance.State.cash < totalCost) return false;

        GameManager.Instance.State.cash -= totalCost;

        if (_holdings.TryGetValue(bondId, out BondHolding holding))
        {
            double totalValue = (holding.AverageEntryPrice * holding.Quantity) + totalCost;
            holding.Quantity += quantity;
            holding.AverageEntryPrice = totalValue / holding.Quantity;
        }
        else
        {
            _holdings[bondId] = new BondHolding(bondId, quantity, bond.CurrentPrice);
        }

        return true;
    }

    public bool SellBond(int bondId, int quantity, bool isSettlementLiquidation = false)
    {
        if (quantity <= 0 || GameManager.Instance == null) return false;

        // 通常売買はStrategy Phaseのみ。Settlementの不足補填時は例外として売却可能
        if (!isSettlementLiquidation)
        {
            if (GameManager.Instance.State.currentPhase != GamePhase.Strategy) return false;
            if (GameManager.Instance.CurrentOverlay != OverlayState.None) return false;
        }

        if (!_bonds.TryGetValue(bondId, out Bond bond)) return false;
        if (!_holdings.TryGetValue(bondId, out BondHolding holding) || holding.Quantity < quantity) return false;

        GameManager.Instance.State.cash += bond.CurrentPrice * quantity;
        holding.Quantity -= quantity;

        if (holding.Quantity <= 0)
        {
            _holdings.Remove(bondId);
        }

        return true;
    }

    // デフォルト処理（回収率は全保有者に同一適用）
    public void ApplyDefault(int bondId, double recoveryRate)
    {
        if (!_bonds.TryGetValue(bondId, out Bond bond) || bond.IsDefaulted) return;
        bond.MarkAsDefaulted(recoveryRate);
        OnBondUpdated?.Invoke(bondId);
    }

    // --- ローン借入（Strategy Phaseのみ可） ---

    public double GetCurrentLoanLimit()
    {
        int wave = GameManager.Instance != null ? GameManager.Instance.State.currentWave : 1;
        return baseLoanLimitPerWave * wave;
    }

    public double GetCurrentLoanBalance()
    {
        return _activeLoans.Where(l => !l.IsRepaid).Sum(l => l.Principal);
    }

    public bool BorrowLoan(double amount)
    {
        if (amount <= 0.0 || GameManager.Instance == null) return false;
        if (GameManager.Instance.State.currentPhase != GamePhase.Strategy) return false;
        if (GameManager.Instance.CurrentOverlay != OverlayState.None) return false;

        if (GetCurrentLoanBalance() + amount > GetCurrentLoanLimit()) return false;

        int loanId = GameManager.Instance.State.IssueNextId();
        double fixedRate = baseGovernmentRate + loanSpreadOverGov;
        var contract = new LoanContract(loanId, amount, fixedRate, GameManager.Instance.State.currentWave);

        _activeLoans.Add(contract);
        GameManager.Instance.State.cash += amount;
        OnLoanBorrowed?.Invoke(contract);
        return true;
    }

    // --- Settlement連携用の集計メソッド ---

    // 債券の利息収入を計算
    public double CalculateTotalBondCouponIncome()
    {
        double total = 0.0;
        foreach (var holding in _holdings.Values)
        {
            if (!_bonds.TryGetValue(holding.BondId, out Bond bond) || bond.IsDefaulted) continue;
            total += bond.FaceValue * bond.CouponRate * holding.Quantity;
        }
        return total;
    }

    // 満期到来債券の元本償還額を計算・保有解消
    public double RedeemMaturedBonds(int currentWave)
    {
        double totalRedemption = 0.0;
        var maturedIds = _holdings.Keys
            .Where(id => _bonds.TryGetValue(id, out Bond b)
                         && !b.IsDefaulted
                         && b.Type == BondType.FixedMaturity
                         && b.MaturityWave <= currentWave)
            .ToList();

        foreach (int id in maturedIds)
        {
            Bond bond = _bonds[id];
            BondHolding holding = _holdings[id];
            totalRedemption += bond.FaceValue * holding.Quantity;
            _holdings.Remove(id);
        }

        return totalRedemption;
    }

    // アクティブなローンの元本・利息返済額を集計し、返済済みにする
    public (double principal, double interest) ProcessLoanRepayments()
    {
        double totalPrincipal = 0.0;
        double totalInterest = 0.0;

        for (int i = 0; i < _activeLoans.Count; i++)
        {
            var loan = _activeLoans[i];
            if (loan.IsRepaid) continue;

            totalPrincipal += loan.Principal;
            totalInterest += loan.GetInterestAmount();
            loan.IsRepaid = true;
        }

        _activeLoans.RemoveAll(l => l.IsRepaid);
        return (totalPrincipal, totalInterest);
    }
}