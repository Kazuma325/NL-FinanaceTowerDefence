public enum FacilityType
{
    Base,     // 中央基地
    Defense,  // 防衛施設
    Wall,     // 壁
    Producer,  // 生産施設
    Headquarters // 本部施設
}

public enum EnemyTargetCategory
{
    Indiscriminate,   // 無差別型
    DefensePriority,  // 防衛施設優先型
    WallPriority,     // 壁優先型
    BaseOnly          // 中央基地攻撃型
}

// ユニット自身が属する領域
public enum UnitDomain
{
    Ground, // 陸上
    Air     // 空中
}

// 攻撃対象とできる領域（3つから1つ保持）
public enum TargetDomain
{
    Ground, // 陸上のみ
    Air,    // 空中のみ
    Both    // 両方
}

public static class DomainUtility
{
    public static bool CanTarget(TargetDomain attackerTargetDomain, UnitDomain targetUnitDomain)
    {
        return attackerTargetDomain == TargetDomain.Both
            || (attackerTargetDomain == TargetDomain.Ground && targetUnitDomain == UnitDomain.Ground)
            || (attackerTargetDomain == TargetDomain.Air && targetUnitDomain == UnitDomain.Air);
    }
}