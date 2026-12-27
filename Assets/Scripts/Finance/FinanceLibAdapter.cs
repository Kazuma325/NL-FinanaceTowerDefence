using UnityEngine;

public static class FinanceLibAdapter
{
    public static double CalcBondPrice(
        double faceValue,
        double annualCouponRate,
        double annualYield,
        ulong remainingPeriods,
        ulong paymentsPerYear = 1,
        double fallback = 0.0)
    {
        if (remainingPeriods == 0) return faceValue;
        var err = FinanceNative.CalculateBondPrice(
            faceValue, annualCouponRate, annualYield, remainingPeriods, paymentsPerYear, out double result);
        return err == FinanceErrorCode.Success ? result : fallback;
    }

    public static double CalcCallPrice(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        double fallback = 0.0)
    {
        if (timeToMaturity <= 0.0) return System.Math.Max(0.0, spotPrice - strikePrice);
        var err = FinanceNative.CalculateEuropeanCallOptionPrice(
            spotPrice, strikePrice, riskFreeRate, volatility, timeToMaturity, out double result);
        return err == FinanceErrorCode.Success ? result : fallback;
    }

    public static double CalcPutPrice(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        double fallback = 0.0)
    {
        if (timeToMaturity <= 0.0) return System.Math.Max(0.0, strikePrice - spotPrice);
        var err = FinanceNative.CalculateEuropeanPutOptionPrice(
            spotPrice, strikePrice, riskFreeRate, volatility, timeToMaturity, out double result);
        return err == FinanceErrorCode.Success ? result : fallback;
    }

    public static double CalcVolatility(double[] returns, ulong periodsPerYear = 30, double fallback = 0.25)
    {
        if (returns == null || returns.Length < 2) return fallback;
        var err = FinanceNative.CalculateAnnualizedVolatility(returns, periodsPerYear, out double result);
        return (err == FinanceErrorCode.Success && result > 0.0) ? result : fallback;
    }

    public static double CalcZeroGrowthStockPrice(double annualDividend, double requiredReturn, double fallback = 100.0)
    {
        if (requiredReturn <= 0.0) return fallback;
        var err = FinanceNative.CalculateZeroGrowthStockPrice(annualDividend, requiredReturn, out double result);
        return (err == FinanceErrorCode.Success && result > 0.0) ? result : fallback;
    }
}