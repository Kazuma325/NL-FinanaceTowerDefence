using System;

[Serializable]
public class Bond
{
    public int Id { get; private set; }
    public string Symbol { get; private set; }
    public BondIssuerType IssuerType { get; private set; }
    public int IssuerId { get; private set; } // 中央政府の場合は -1 など
    public BondType Type { get; private set; }

    public double FaceValue { get; private set; }      // 額面
    public double CouponRate { get; private set; }     // 発行時固定利率
    public int MaturityWave { get; private set; }      // 満期ウェーブ（永久債は -1）

    public double CurrentPrice { get; private set; }
    public double CreditSpread { get; private set; }   // 企業債の信用スプレッド
    public bool IsDefaulted { get; private set; }      // デフォルト状態

    public Bond(
        int id,
        string symbol,
        BondIssuerType issuerType,
        int issuerId,
        BondType type,
        double faceValue,
        double couponRate,
        int maturityWave)
    {
        Id = id;
        Symbol = symbol;
        IssuerType = issuerType;
        IssuerId = issuerId;
        Type = type;
        FaceValue = Math.Max(1.0, faceValue);
        CouponRate = Math.Max(0.0, couponRate);
        MaturityWave = type == BondType.Perpetual ? -1 : maturityWave;
        CurrentPrice = FaceValue;
        CreditSpread = 0.0;
        IsDefaulted = false;
    }

    public void UpdatePricing(double newPrice, double creditSpread)
    {
        if (IsDefaulted) return;
        CurrentPrice = Math.Max(0.01, newPrice);
        CreditSpread = Math.Max(0.0, creditSpread);
    }

    public void MarkAsDefaulted(double recoveryRate)
    {
        IsDefaulted = true;
        double clampedRate = Math.Clamp(recoveryRate, 0.0, 1.0);
        CurrentPrice = FaceValue * clampedRate;
    }
}

[Serializable]
public class BondHolding
{
    public int BondId { get; private set; }
    public int Quantity { get; set; }
    public double AverageEntryPrice { get; set; }

    public BondHolding(int bondId, int quantity, double entryPrice)
    {
        BondId = bondId;
        Quantity = quantity;
        AverageEntryPrice = entryPrice;
    }
}