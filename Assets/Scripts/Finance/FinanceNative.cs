using System;
using System.Runtime.InteropServices;

public enum FinanceErrorCode
{
    Success = 0,
    InvalidArgument = 1,
    Overflow = 2,
    CalculationError = 3,
    UnknownError = 4
}

public static class FinanceNative
{
    [DllImport(
        "FinanceLibUnity",
        CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateNPV(
        [In] double[] cashFlows,
        int count,
        double rate,
        out double result);

    [DllImport(
        "FinanceLibUnity",
        CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateNPVWithPeriods(
        [In] double[] amounts,
        [In] ulong[] periods,
        int count,
        double rate,
        out double result);

    [DllImport(
        "FinanceLibUnity",
        CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateIRR(
        [In] double[] cashFlows,
        int count,
        out double result);

    [DllImport(
        "FinanceLibUnity",
        CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateIRRWithPeriods(
        [In] double[] amounts,
        [In] ulong[] periods,
        int count,
        out double result);

    [DllImport(
    "FinanceLibUnity",
    CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateBondPrice(
    double faceValue,
    double annualCouponRate,
    double annualYield,
    ulong remainingPeriods,
    ulong paymentsPerYear,
    out double result);

    [DllImport(
        "FinanceLibUnity",
        CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateBondYieldToMaturity(
        double marketPrice,
        double faceValue,
        double annualCouponRate,
        ulong remainingPeriods,
        ulong paymentsPerYear,
        out double result);

    [DllImport(
        "FinanceLibUnity",
        CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateMacaulayDuration(
        double faceValue,
        double annualCouponRate,
        double annualYield,
        ulong remainingPeriods,
        ulong paymentsPerYear,
        out double result);

    [DllImport(
        "FinanceLibUnity",
        CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateModifiedDuration(
        double faceValue,
        double annualCouponRate,
        double annualYield,
        ulong remainingPeriods,
        ulong paymentsPerYear,
        out double result);

    [DllImport(
        "FinanceLibUnity",
        CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateBondConvexity(
        double faceValue,
        double annualCouponRate,
        double annualYield,
        ulong remainingPeriods,
        ulong paymentsPerYear,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanCallOptionPrice(
    double spotPrice,
    double strikePrice,
    double riskFreeRate,
    double volatility,
    double timeToMaturity,
    out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanPutOptionPrice(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanCallOptionPriceWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanPutOptionPriceWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result);

    // 配当利回りなし

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanCallDelta(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanPutDelta(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanGamma(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanVega(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanCallTheta(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanPutTheta(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanCallRho(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanPutRho(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result);


    // 配当利回りあり

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanCallDeltaWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanPutDeltaWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanGammaWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanVegaWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanCallThetaWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanPutThetaWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanCallRhoWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanPutRhoWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result);

    // =========================================================
    // Compound Interest
    // =========================================================

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateFutureValue(
        double presentValue, double rate, ulong periods, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculatePresentValue(
        double futureValue, double rate, ulong periods, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateFutureValueWithAnnualRate(
        double presentValue, double annualRate, double years,
        ulong periodsPerYear, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculatePresentValueWithAnnualRate(
        double futureValue, double annualRate, double years,
        ulong periodsPerYear, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateFutureValueContinuous(
        double presentValue, double rate, double periods, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculatePresentValueContinuous(
        double futureValue, double rate, double periods, out double result);


    // =========================================================
    // Discounting
    // =========================================================

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateDiscountFactor(
        double rate, ulong periods, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateDiscountFactorWithAnnualRate(
        double annualRate, double years, ulong periodsPerYear, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateDiscountFactorContinuous(
        double rate, double periods, out double result);


    // =========================================================
    // Annuity
    // =========================================================

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateAnnuityPresentValue(
        double payment, double rate, ulong periods, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateAnnuityFutureValue(
        double payment, double rate, ulong periods, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateAnnuityPresentValueWithAnnualRate(
        double payment, double annualRate, double years,
        ulong periodsPerYear, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateAnnuityFutureValueWithAnnualRate(
        double payment, double annualRate, double years,
        ulong periodsPerYear, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateAnnuityDuePresentValue(
        double payment, double rate, ulong periods, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateAnnuityDueFutureValue(
        double payment, double rate, ulong periods, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateAnnuityDuePresentValueWithAnnualRate(
        double payment, double annualRate, double years,
        ulong periodsPerYear, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateAnnuityDueFutureValueWithAnnualRate(
        double payment, double annualRate, double years,
        ulong periodsPerYear, out double result);


    // =========================================================
    // Perpetuity
    // =========================================================

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculatePerpetuityPresentValue(
        double payment, double rate, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculatePerpetuityDuePresentValue(
        double payment, double rate, out double result);


    // =========================================================
    // Payback Period / Profitability Index
    // =========================================================

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculatePaybackPeriod(
        [In] double[] amounts, [In] ulong[] periods,
        int count, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateDiscountedPaybackPeriod(
        [In] double[] amounts, [In] ulong[] periods,
        int count, double rate, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateProfitabilityIndex(
        [In] double[] amounts, [In] ulong[] periods,
        int count, double rate, out double result);


    // =========================================================
    // Investment Analysis
    // =========================================================

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateCompoundAnnualGrowthRate(
        double beginningValue, double endingValue, double years,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculatePortfolioMarketValue(
        [In] double[] marketValues, int count, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculatePortfolioWeights(
        [In] double[] marketValues, int count, [Out] double[] weights);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculatePortfolioTotalReturn(
        [In] double[] initialInvestments,
        [In] double[] currentMarketValues,
        [In] double[] dividendsReceived,
        int count,
        out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateVariance(
        [In] double[] returns, int count, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateStandardDeviation(
        [In] double[] returns, int count, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateAnnualizedVolatility(
        [In] double[] returns, int count,
        ulong periodsPerYear, out double result);


    // =========================================================
    // Option Implied Volatility
    // =========================================================

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanCallImpliedVolatility(
        double marketPrice, double spotPrice, double strikePrice,
        double riskFreeRate, double timeToMaturity, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanPutImpliedVolatility(
        double marketPrice, double spotPrice, double strikePrice,
        double riskFreeRate, double timeToMaturity, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanCallImpliedVolatilityWithDividendYield(
        double marketPrice, double spotPrice, double strikePrice,
        double riskFreeRate, double dividendYield,
        double timeToMaturity, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateEuropeanPutImpliedVolatilityWithDividendYield(
        double marketPrice, double spotPrice, double strikePrice,
        double riskFreeRate, double dividendYield,
        double timeToMaturity, out double result);


    // =========================================================
    // Dividend Discount Model
    // =========================================================

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateZeroGrowthStockPrice(
        double annualDividend, double requiredRateOfReturn, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateGordonGrowthStockPrice(
        double nextYearDividend, double requiredRateOfReturn,
        double dividendGrowthRate, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateGordonGrowthStockPriceFromCurrentDividend(
        double currentDividend, double requiredRateOfReturn,
        double dividendGrowthRate, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateTwoStageDividendDiscountStockPrice(
        double currentDividend, double requiredRateOfReturn,
        double highGrowthRate, double stableGrowthRate,
        ulong highGrowthPeriods, out double result);


    // =========================================================
    // Stock Valuation
    // =========================================================

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculatePriceEarningsRatio(
        double stockPrice, double earningsPerShare, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateStockPriceFromPER(
        double earningsPerShare, double priceEarningsRatio, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculatePriceBookRatio(
        double stockPrice, double bookValuePerShare, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateStockPriceFromPBR(
        double bookValuePerShare, double priceBookRatio, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateDividendYield(
        double annualDividendPerShare, double stockPrice, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateAnnualDividendFromYield(
        double stockPrice, double dividendYield, out double result);

    [DllImport("FinanceLibUnity", CallingConvention = CallingConvention.Cdecl)]
    private static extern int Finance_CalculateStockTotalReturn(
        double purchasePrice, double sellingPrice,
        double dividendsReceived, out double result);

    // NPV: 配列の添字を期間として扱う
    public static FinanceErrorCode CalculateNPV(
        double[] cashFlows,
        double rate,
        out double result)
    {
        if (cashFlows == null || cashFlows.Length == 0)
        {
            result = double.NaN;
            return FinanceErrorCode.InvalidArgument;
        }

        int errorCode = Finance_CalculateNPV(
            cashFlows,
            cashFlows.Length,
            rate,
            out result);

        return (FinanceErrorCode)errorCode;
    }

    // NPV: 期間を個別に指定する
    public static FinanceErrorCode CalculateNPVWithPeriods(
        double[] amounts,
        ulong[] periods,
        double rate,
        out double result)
    {
        if (amounts == null ||
            periods == null ||
            amounts.Length == 0 ||
            amounts.Length != periods.Length)
        {
            result = double.NaN;
            return FinanceErrorCode.InvalidArgument;
        }

        int errorCode = Finance_CalculateNPVWithPeriods(
            amounts,
            periods,
            amounts.Length,
            rate,
            out result);

        return (FinanceErrorCode)errorCode;
    }

    // IRR: 配列の添字を期間として扱う
    public static FinanceErrorCode CalculateIRR(
        double[] cashFlows,
        out double result)
    {
        if (cashFlows == null || cashFlows.Length == 0)
        {
            result = double.NaN;
            return FinanceErrorCode.InvalidArgument;
        }

        int errorCode = Finance_CalculateIRR(
            cashFlows,
            cashFlows.Length,
            out result);

        return (FinanceErrorCode)errorCode;
    }

    // IRR: 期間を個別に指定する
    public static FinanceErrorCode CalculateIRRWithPeriods(
        double[] amounts,
        ulong[] periods,
        out double result)
    {
        if (amounts == null ||
            periods == null ||
            amounts.Length == 0 ||
            amounts.Length != periods.Length)
        {
            result = double.NaN;
            return FinanceErrorCode.InvalidArgument;
        }

        int errorCode = Finance_CalculateIRRWithPeriods(
            amounts,
            periods,
            amounts.Length,
            out result);

        return (FinanceErrorCode)errorCode;
    }

    // 債券価格
    public static FinanceErrorCode CalculateBondPrice(
        double faceValue,
        double annualCouponRate,
        double annualYield,
        ulong remainingPeriods,
        ulong paymentsPerYear,
        out double result)
    {
        int errorCode = Finance_CalculateBondPrice(
            faceValue,
            annualCouponRate,
            annualYield,
            remainingPeriods,
            paymentsPerYear,
            out result);

        return (FinanceErrorCode)errorCode;
    }

    // 最終利回り（YTM）
    public static FinanceErrorCode CalculateBondYieldToMaturity(
        double marketPrice,
        double faceValue,
        double annualCouponRate,
        ulong remainingPeriods,
        ulong paymentsPerYear,
        out double result)
    {
        int errorCode = Finance_CalculateBondYieldToMaturity(
            marketPrice,
            faceValue,
            annualCouponRate,
            remainingPeriods,
            paymentsPerYear,
            out result);

        return (FinanceErrorCode)errorCode;
    }

    // マコーレー・デュレーション
    public static FinanceErrorCode CalculateMacaulayDuration(
        double faceValue,
        double annualCouponRate,
        double annualYield,
        ulong remainingPeriods,
        ulong paymentsPerYear,
        out double result)
    {
        int errorCode = Finance_CalculateMacaulayDuration(
            faceValue,
            annualCouponRate,
            annualYield,
            remainingPeriods,
            paymentsPerYear,
            out result);

        return (FinanceErrorCode)errorCode;
    }

    // 修正デュレーション
    public static FinanceErrorCode CalculateModifiedDuration(
        double faceValue,
        double annualCouponRate,
        double annualYield,
        ulong remainingPeriods,
        ulong paymentsPerYear,
        out double result)
    {
        int errorCode = Finance_CalculateModifiedDuration(
            faceValue,
            annualCouponRate,
            annualYield,
            remainingPeriods,
            paymentsPerYear,
            out result);

        return (FinanceErrorCode)errorCode;
    }

    // コンベクシティ
    public static FinanceErrorCode CalculateBondConvexity(
        double faceValue,
        double annualCouponRate,
        double annualYield,
        ulong remainingPeriods,
        ulong paymentsPerYear,
        out double result)
    {
        int errorCode = Finance_CalculateBondConvexity(
            faceValue,
            annualCouponRate,
            annualYield,
            remainingPeriods,
            paymentsPerYear,
            out result);

        return (FinanceErrorCode)errorCode;
    }

    public static FinanceErrorCode CalculateEuropeanCallOptionPrice(
    double spotPrice,
    double strikePrice,
    double riskFreeRate,
    double volatility,
    double timeToMaturity,
    out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanCallOptionPrice(
            spotPrice,
            strikePrice,
            riskFreeRate,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanPutOptionPrice(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanPutOptionPrice(
            spotPrice,
            strikePrice,
            riskFreeRate,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanCallOptionPriceWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanCallOptionPriceWithDividendYield(
            spotPrice,
            strikePrice,
            riskFreeRate,
            dividendYield,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanPutOptionPriceWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanPutOptionPriceWithDividendYield(
            spotPrice,
            strikePrice,
            riskFreeRate,
            dividendYield,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanCallDelta(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanCallDelta(
            spotPrice,
            strikePrice,
            riskFreeRate,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanPutDelta(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanPutDelta(
            spotPrice,
            strikePrice,
            riskFreeRate,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanGamma(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanGamma(
            spotPrice,
            strikePrice,
            riskFreeRate,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanVega(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanVega(
            spotPrice,
            strikePrice,
            riskFreeRate,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanCallTheta(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanCallTheta(
            spotPrice,
            strikePrice,
            riskFreeRate,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanPutTheta(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanPutTheta(
            spotPrice,
            strikePrice,
            riskFreeRate,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanCallRho(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanCallRho(
            spotPrice,
            strikePrice,
            riskFreeRate,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanPutRho(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanPutRho(
            spotPrice,
            strikePrice,
            riskFreeRate,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanCallDeltaWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanCallDeltaWithDividendYield(
            spotPrice,
            strikePrice,
            riskFreeRate,
            dividendYield,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanPutDeltaWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanPutDeltaWithDividendYield(
            spotPrice,
            strikePrice,
            riskFreeRate,
            dividendYield,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanGammaWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanGammaWithDividendYield(
            spotPrice,
            strikePrice,
            riskFreeRate,
            dividendYield,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanVegaWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanVegaWithDividendYield(
            spotPrice,
            strikePrice,
            riskFreeRate,
            dividendYield,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanCallThetaWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanCallThetaWithDividendYield(
            spotPrice,
            strikePrice,
            riskFreeRate,
            dividendYield,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanPutThetaWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanPutThetaWithDividendYield(
            spotPrice,
            strikePrice,
            riskFreeRate,
            dividendYield,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanCallRhoWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanCallRhoWithDividendYield(
            spotPrice,
            strikePrice,
            riskFreeRate,
            dividendYield,
            volatility,
            timeToMaturity,
            out result);
    }

    public static FinanceErrorCode CalculateEuropeanPutRhoWithDividendYield(
        double spotPrice,
        double strikePrice,
        double riskFreeRate,
        double dividendYield,
        double volatility,
        double timeToMaturity,
        out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanPutRhoWithDividendYield(
            spotPrice,
            strikePrice,
            riskFreeRate,
            dividendYield,
            volatility,
            timeToMaturity,
            out result);
    }

    // =========================================================
    // Compound Interest
    // =========================================================

    public static FinanceErrorCode CalculateFutureValue(
        double presentValue, double rate, ulong periods, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateFutureValue(
            presentValue, rate, periods, out result);
    }

    public static FinanceErrorCode CalculatePresentValue(
        double futureValue, double rate, ulong periods, out double result)
    {
        return (FinanceErrorCode)Finance_CalculatePresentValue(
            futureValue, rate, periods, out result);
    }

    public static FinanceErrorCode CalculateFutureValueWithAnnualRate(
        double presentValue, double annualRate, double years,
        ulong periodsPerYear, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateFutureValueWithAnnualRate(
            presentValue, annualRate, years, periodsPerYear, out result);
    }

    public static FinanceErrorCode CalculatePresentValueWithAnnualRate(
        double futureValue, double annualRate, double years,
        ulong periodsPerYear, out double result)
    {
        return (FinanceErrorCode)Finance_CalculatePresentValueWithAnnualRate(
            futureValue, annualRate, years, periodsPerYear, out result);
    }

    public static FinanceErrorCode CalculateFutureValueContinuous(
        double presentValue, double rate, double periods, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateFutureValueContinuous(
            presentValue, rate, periods, out result);
    }

    public static FinanceErrorCode CalculatePresentValueContinuous(
        double futureValue, double rate, double periods, out double result)
    {
        return (FinanceErrorCode)Finance_CalculatePresentValueContinuous(
            futureValue, rate, periods, out result);
    }


    // =========================================================
    // Discounting
    // =========================================================

    public static FinanceErrorCode CalculateDiscountFactor(
        double rate, ulong periods, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateDiscountFactor(
            rate, periods, out result);
    }

    public static FinanceErrorCode CalculateDiscountFactorWithAnnualRate(
        double annualRate, double years, ulong periodsPerYear, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateDiscountFactorWithAnnualRate(
            annualRate, years, periodsPerYear, out result);
    }

    public static FinanceErrorCode CalculateDiscountFactorContinuous(
        double rate, double periods, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateDiscountFactorContinuous(
            rate, periods, out result);
    }


    // =========================================================
    // Annuity
    // =========================================================

    public static FinanceErrorCode CalculateAnnuityPresentValue(
        double payment, double rate, ulong periods, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateAnnuityPresentValue(
            payment, rate, periods, out result);
    }

    public static FinanceErrorCode CalculateAnnuityFutureValue(
        double payment, double rate, ulong periods, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateAnnuityFutureValue(
            payment, rate, periods, out result);
    }

    public static FinanceErrorCode CalculateAnnuityPresentValueWithAnnualRate(
        double payment, double annualRate, double years,
        ulong periodsPerYear, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateAnnuityPresentValueWithAnnualRate(
            payment, annualRate, years, periodsPerYear, out result);
    }

    public static FinanceErrorCode CalculateAnnuityFutureValueWithAnnualRate(
        double payment, double annualRate, double years,
        ulong periodsPerYear, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateAnnuityFutureValueWithAnnualRate(
            payment, annualRate, years, periodsPerYear, out result);
    }

    public static FinanceErrorCode CalculateAnnuityDuePresentValue(
        double payment, double rate, ulong periods, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateAnnuityDuePresentValue(
            payment, rate, periods, out result);
    }

    public static FinanceErrorCode CalculateAnnuityDueFutureValue(
        double payment, double rate, ulong periods, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateAnnuityDueFutureValue(
            payment, rate, periods, out result);
    }

    public static FinanceErrorCode CalculateAnnuityDuePresentValueWithAnnualRate(
        double payment, double annualRate, double years,
        ulong periodsPerYear, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateAnnuityDuePresentValueWithAnnualRate(
            payment, annualRate, years, periodsPerYear, out result);
    }

    public static FinanceErrorCode CalculateAnnuityDueFutureValueWithAnnualRate(
        double payment, double annualRate, double years,
        ulong periodsPerYear, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateAnnuityDueFutureValueWithAnnualRate(
            payment, annualRate, years, periodsPerYear, out result);
    }


    // =========================================================
    // Perpetuity
    // =========================================================

    public static FinanceErrorCode CalculatePerpetuityPresentValue(
        double payment, double rate, out double result)
    {
        return (FinanceErrorCode)Finance_CalculatePerpetuityPresentValue(
            payment, rate, out result);
    }

    public static FinanceErrorCode CalculatePerpetuityDuePresentValue(
        double payment, double rate, out double result)
    {
        return (FinanceErrorCode)Finance_CalculatePerpetuityDuePresentValue(
            payment, rate, out result);
    }


    // =========================================================
    // Payback Period / Profitability Index
    // =========================================================

    public static FinanceErrorCode CalculatePaybackPeriod(
        double[] amounts, ulong[] periods, out double result)
    {
        if (amounts == null || periods == null ||
            amounts.Length == 0 || amounts.Length != periods.Length)
        {
            result = double.NaN;
            return FinanceErrorCode.InvalidArgument;
        }

        return (FinanceErrorCode)Finance_CalculatePaybackPeriod(
            amounts, periods, amounts.Length, out result);
    }

    public static FinanceErrorCode CalculateDiscountedPaybackPeriod(
        double[] amounts, ulong[] periods, double rate, out double result)
    {
        if (amounts == null || periods == null ||
            amounts.Length == 0 || amounts.Length != periods.Length)
        {
            result = double.NaN;
            return FinanceErrorCode.InvalidArgument;
        }

        return (FinanceErrorCode)Finance_CalculateDiscountedPaybackPeriod(
            amounts, periods, amounts.Length, rate, out result);
    }

    public static FinanceErrorCode CalculateProfitabilityIndex(
        double[] amounts, ulong[] periods, double rate, out double result)
    {
        if (amounts == null || periods == null ||
            amounts.Length == 0 || amounts.Length != periods.Length)
        {
            result = double.NaN;
            return FinanceErrorCode.InvalidArgument;
        }

        return (FinanceErrorCode)Finance_CalculateProfitabilityIndex(
            amounts, periods, amounts.Length, rate, out result);
    }


    // =========================================================
    // Investment Analysis
    // =========================================================

    public static FinanceErrorCode CalculateCompoundAnnualGrowthRate(
        double beginningValue, double endingValue, double years, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateCompoundAnnualGrowthRate(
            beginningValue, endingValue, years, out result);
    }

    public static FinanceErrorCode CalculatePortfolioMarketValue(
        double[] marketValues, out double result)
    {
        if (marketValues == null || marketValues.Length == 0)
        {
            result = double.NaN;
            return FinanceErrorCode.InvalidArgument;
        }

        return (FinanceErrorCode)Finance_CalculatePortfolioMarketValue(
            marketValues, marketValues.Length, out result);
    }

    public static FinanceErrorCode CalculatePortfolioWeights(
        double[] marketValues, out double[] weights)
    {
        if (marketValues == null || marketValues.Length == 0)
        {
            weights = null;
            return FinanceErrorCode.InvalidArgument;
        }

        weights = new double[marketValues.Length];

        int errorCode = Finance_CalculatePortfolioWeights(
            marketValues, marketValues.Length, weights);

        if (errorCode != (int)FinanceErrorCode.Success)
            weights = null;

        return (FinanceErrorCode)errorCode;
    }

    public static FinanceErrorCode CalculatePortfolioTotalReturn(
        double[] initialInvestments,
        double[] currentMarketValues,
        double[] dividendsReceived,
        out double result)
    {
        if (initialInvestments == null ||
            currentMarketValues == null ||
            dividendsReceived == null ||
            initialInvestments.Length == 0 ||
            initialInvestments.Length != currentMarketValues.Length ||
            initialInvestments.Length != dividendsReceived.Length)
        {
            result = double.NaN;
            return FinanceErrorCode.InvalidArgument;
        }

        return (FinanceErrorCode)Finance_CalculatePortfolioTotalReturn(
            initialInvestments,
            currentMarketValues,
            dividendsReceived,
            initialInvestments.Length,
            out result);
    }

    public static FinanceErrorCode CalculateVariance(
        double[] returns, out double result)
    {
        if (returns == null || returns.Length == 0)
        {
            result = double.NaN;
            return FinanceErrorCode.InvalidArgument;
        }

        return (FinanceErrorCode)Finance_CalculateVariance(
            returns, returns.Length, out result);
    }

    public static FinanceErrorCode CalculateStandardDeviation(
        double[] returns, out double result)
    {
        if (returns == null || returns.Length == 0)
        {
            result = double.NaN;
            return FinanceErrorCode.InvalidArgument;
        }

        return (FinanceErrorCode)Finance_CalculateStandardDeviation(
            returns, returns.Length, out result);
    }

    public static FinanceErrorCode CalculateAnnualizedVolatility(
        double[] returns, ulong periodsPerYear, out double result)
    {
        if (returns == null || returns.Length == 0)
        {
            result = double.NaN;
            return FinanceErrorCode.InvalidArgument;
        }

        return (FinanceErrorCode)Finance_CalculateAnnualizedVolatility(
            returns, returns.Length, periodsPerYear, out result);
    }


    // =========================================================
    // Option Implied Volatility
    // =========================================================

    public static FinanceErrorCode CalculateEuropeanCallImpliedVolatility(
        double marketPrice, double spotPrice, double strikePrice,
        double riskFreeRate, double timeToMaturity, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanCallImpliedVolatility(
            marketPrice, spotPrice, strikePrice,
            riskFreeRate, timeToMaturity, out result);
    }

    public static FinanceErrorCode CalculateEuropeanPutImpliedVolatility(
        double marketPrice, double spotPrice, double strikePrice,
        double riskFreeRate, double timeToMaturity, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanPutImpliedVolatility(
            marketPrice, spotPrice, strikePrice,
            riskFreeRate, timeToMaturity, out result);
    }

    public static FinanceErrorCode CalculateEuropeanCallImpliedVolatilityWithDividendYield(
        double marketPrice, double spotPrice, double strikePrice,
        double riskFreeRate, double dividendYield,
        double timeToMaturity, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanCallImpliedVolatilityWithDividendYield(
            marketPrice, spotPrice, strikePrice,
            riskFreeRate, dividendYield, timeToMaturity, out result);
    }

    public static FinanceErrorCode CalculateEuropeanPutImpliedVolatilityWithDividendYield(
        double marketPrice, double spotPrice, double strikePrice,
        double riskFreeRate, double dividendYield,
        double timeToMaturity, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateEuropeanPutImpliedVolatilityWithDividendYield(
            marketPrice, spotPrice, strikePrice,
            riskFreeRate, dividendYield, timeToMaturity, out result);
    }


    // =========================================================
    // Dividend Discount Model
    // =========================================================

    public static FinanceErrorCode CalculateZeroGrowthStockPrice(
        double annualDividend, double requiredRateOfReturn, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateZeroGrowthStockPrice(
            annualDividend, requiredRateOfReturn, out result);
    }

    public static FinanceErrorCode CalculateGordonGrowthStockPrice(
        double nextYearDividend, double requiredRateOfReturn,
        double dividendGrowthRate, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateGordonGrowthStockPrice(
            nextYearDividend, requiredRateOfReturn, dividendGrowthRate, out result);
    }

    public static FinanceErrorCode CalculateGordonGrowthStockPriceFromCurrentDividend(
        double currentDividend, double requiredRateOfReturn,
        double dividendGrowthRate, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateGordonGrowthStockPriceFromCurrentDividend(
            currentDividend, requiredRateOfReturn, dividendGrowthRate, out result);
    }

    public static FinanceErrorCode CalculateTwoStageDividendDiscountStockPrice(
        double currentDividend, double requiredRateOfReturn,
        double highGrowthRate, double stableGrowthRate,
        ulong highGrowthPeriods, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateTwoStageDividendDiscountStockPrice(
            currentDividend, requiredRateOfReturn,
            highGrowthRate, stableGrowthRate, highGrowthPeriods, out result);
    }


    // =========================================================
    // Stock Valuation
    // =========================================================

    public static FinanceErrorCode CalculatePriceEarningsRatio(
        double stockPrice, double earningsPerShare, out double result)
    {
        return (FinanceErrorCode)Finance_CalculatePriceEarningsRatio(
            stockPrice, earningsPerShare, out result);
    }

    public static FinanceErrorCode CalculateStockPriceFromPER(
        double earningsPerShare, double priceEarningsRatio, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateStockPriceFromPER(
            earningsPerShare, priceEarningsRatio, out result);
    }

    public static FinanceErrorCode CalculatePriceBookRatio(
        double stockPrice, double bookValuePerShare, out double result)
    {
        return (FinanceErrorCode)Finance_CalculatePriceBookRatio(
            stockPrice, bookValuePerShare, out result);
    }

    public static FinanceErrorCode CalculateStockPriceFromPBR(
        double bookValuePerShare, double priceBookRatio, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateStockPriceFromPBR(
            bookValuePerShare, priceBookRatio, out result);
    }

    public static FinanceErrorCode CalculateDividendYield(
        double annualDividendPerShare, double stockPrice, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateDividendYield(
            annualDividendPerShare, stockPrice, out result);
    }

    public static FinanceErrorCode CalculateAnnualDividendFromYield(
        double stockPrice, double dividendYield, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateAnnualDividendFromYield(
            stockPrice, dividendYield, out result);
    }

    public static FinanceErrorCode CalculateStockTotalReturn(
        double purchasePrice, double sellingPrice,
        double dividendsReceived, out double result)
    {
        return (FinanceErrorCode)Finance_CalculateStockTotalReturn(
            purchasePrice, sellingPrice, dividendsReceived, out result);
    }
}