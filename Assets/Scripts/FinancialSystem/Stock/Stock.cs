using System;

[Serializable]
public class Stock
{
    public int Id { get; private set; }
    public string Symbol { get; private set; }
    public StockKind Kind { get; private set; }

    public int LinkedFacilityId { get; private set; } = -1; // 個別施設株式の場合のみ使用
    public int IssuedShares { get; private set; }
    public double CurrentPrice { get; private set; }
    public bool IsTradable { get; private set; } = true;

    public Stock(
        int id,
        string symbol,
        StockKind kind,
        double initialPrice,
        int issuedShares,
        int linkedFacilityId = -1)
    {
        Id = id;
        Symbol = symbol;
        Kind = kind;
        CurrentPrice = Math.Max(0.01, initialPrice);
        IssuedShares = Math.Max(1, issuedShares);
        LinkedFacilityId = linkedFacilityId;
        IsTradable = true;
    }

    public void SetPrice(double newPrice)
    {
        if (!IsTradable) return;
        CurrentPrice = Math.Max(0.01, newPrice);
    }

    // 施設破壊時の確定処理：株価を0にし、取引不能にする
    public void MarkAsDestroyed()
    {
        CurrentPrice = 0.0;
        IsTradable = false;
    }
}