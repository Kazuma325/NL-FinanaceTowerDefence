using System;

[Serializable]
public class StockPosition
{
    public int PositionId { get; private set; }
    public int StockId { get; private set; }
    public PositionType Type { get; private set; }
    public int Quantity { get; set; }
    public double EntryPrice { get; private set; }
    public double Leverage { get; private set; } // 現物・空売りの基本は1.0以上（仮）

    public bool IsMarginPosition => Type == PositionType.MarginLong || Type == PositionType.Short;

    public StockPosition(
        int positionId,
        int stockId,
        PositionType type,
        int quantity,
        double entryPrice,
        double leverage = 1.0)
    {
        PositionId = positionId;
        StockId = stockId;
        Type = type;
        Quantity = quantity;
        EntryPrice = entryPrice;
        Leverage = Math.Max(1.0, leverage);
    }

    // 含み損益（買い：現在価格 - 建値、空売り：建値 - 現在価格）
    public double GetUnrealizedPnL(double currentPrice)
    {
        if (Type == PositionType.Short)
        {
            return (EntryPrice - currentPrice) * Quantity;
        }
        return (currentPrice - EntryPrice) * Quantity;
    }

    // 含み損率（正の値が大きいほど損失率が大きい）
    public double GetUnrealizedLossRate(double currentPrice)
    {
        double basis = EntryPrice * Quantity;
        if (basis <= 0.0) return 0.0;
        double pnl = GetUnrealizedPnL(currentPrice);
        return -pnl / basis;
    }

    // 必要証拠金の暫定計算（後から仕様確定時に差し替え）
    public double GetRequiredMargin(double currentPrice)
    {
        if (!IsMarginPosition) return 0.0;
        return (currentPrice * Quantity) / Leverage;
    }
}