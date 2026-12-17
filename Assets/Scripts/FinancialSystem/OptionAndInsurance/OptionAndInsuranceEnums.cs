public enum OptionUnderlyingType
{
    BaseHp,          // 中央基地HP（保険型）
    Resource,        // 各資源の市場価格
    Manufacturer     // 各製造会社の株式
    // 確定仕様：個別防衛施設株式は原資産にしない
}

public enum OptionType
{
    Call,
    Put
}

public enum InsuranceType
{
    BaseProtection,   // 中央基地保険
    FacilityRepair,   // 施設修理保険
    MinorDamage       // 軽度損傷保険
}