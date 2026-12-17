using System;

[Serializable]
public class OptionContract
{
    public int ContractId { get; private set; }
    public OptionUnderlyingType UnderlyingType { get; private set; }
    public int UnderlyingId { get; private set; } // ResourceTypeのint値、または会社StockId（BaseHpなら -1）
    public OptionType Type { get; private set; }

    public double StrikePrice { get; private set; }
    public int ExpirationWave { get; private set; }
    public int Quantity { get; private set; }
    public double PremiumPaid { get; private set; } // 1単位あたりの購入時プレミアム
    public bool IsLong { get; private set; }        // true: 買い, false: 売り

    public bool IsSettled { get; set; }

    public OptionContract(
        int contractId,
        OptionUnderlyingType underlyingType,
        int underlyingId,
        OptionType type,
        double strikePrice,
        int expirationWave,
        int quantity,
        double premiumPaid,
        bool isLong)
    {
        ContractId = contractId;
        UnderlyingType = underlyingType;
        UnderlyingId = underlyingId;
        Type = type;
        StrikePrice = Math.Max(0.0, strikePrice);
        ExpirationWave = expirationWave;
        Quantity = Math.Max(1, quantity);
        PremiumPaid = Math.Max(0.0, premiumPaid);
        IsLong = isLong;
        IsSettled = false;
    }

    // 満期時のペイオフ（1単位あたり）
    public double CalculateUnitPayoff(double spotPrice)
    {
        if (Type == OptionType.Call)
        {
            return Math.Max(0.0, spotPrice - StrikePrice);
        }
        return Math.Max(0.0, StrikePrice - spotPrice);
    }
}