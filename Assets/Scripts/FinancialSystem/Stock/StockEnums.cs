public enum StockKind
{
    Facility,        // 個別防衛施設の株式
    Manufacturer,    // 防衛施設製造会社の株式
    ProducerCompany  // 資源生産会社の株式
}

public enum PositionType
{
    Spot,         // 現物買い
    MarginLong,   // 信用買い
    Short         // 空売り
}