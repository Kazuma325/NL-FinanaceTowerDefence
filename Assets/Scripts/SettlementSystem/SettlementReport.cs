using System;
using System.Collections.Generic;

[Serializable]
public class SettlementReport
{
    public int Wave;

    // --- 収入項目 ---
    public double BondCouponIncome;
    public double BondRedemptionIncome;
    public double InsuranceIncome;
    public double OptionIncome;
    public double EnemyKillCashIncome;
    public Dictionary<ResourceType, float> GainedResources = new Dictionary<ResourceType, float>();

    // --- 支出項目 ---
    public double LoanPrincipalRepayment;
    public double LoanInterestRepayment;
    public double OptionExpense;

    // --- 集計（実現損益 vs 含み損益） ---
    public double TotalCashIncome =>
        BondCouponIncome + BondRedemptionIncome + InsuranceIncome + OptionIncome + EnemyKillCashIncome;

    public double TotalCashExpense =>
        LoanPrincipalRepayment + LoanInterestRepayment + OptionExpense;

    public double NetCashFlow => TotalCashIncome - TotalCashExpense;

    // Settlement後の現金残高と、資金不足額（0より大きければ補填売却が必要）
    public double CashAfterSettlement;
    public double CashShortfall;

    // 含み損益（実現損益とは区別して表示）
    public double UnrealizedStockPnL;
    public double UnrealizedBondPnL;
    public double TotalUnrealizedPnL => UnrealizedStockPnL + UnrealizedBondPnL;
    public double ComprehensivePnL => NetCashFlow + TotalUnrealizedPnL;
}