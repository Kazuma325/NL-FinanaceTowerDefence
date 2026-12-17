using System;

[Serializable]
public class InsuranceContract
{
    public int ContractId { get; private set; }
    public InsuranceType Type { get; private set; }
    public int TargetFacilityId { get; private set; } // -1なら全施設一括または基地対象（未決定対応）
    public double Premium { get; private set; }
    public double CoverageAmount { get; private set; }
    public double TriggerRatio { get; private set; }  // 発動条件となるHP比率や損傷率の閾値
    public bool PayOnceOnly { get; private set; }     // 1契約につき1回だけ支払うか（未決定対応）

    public int TriggerCount { get; set; }
    public int ExpirationWave { get; private set; }
    public bool IsExpired { get; set; }

    public InsuranceContract(
        int contractId,
        InsuranceType type,
        int targetFacilityId,
        double premium,
        double coverageAmount,
        double triggerRatio,
        int expirationWave,
        bool payOnceOnly = true)
    {
        ContractId = contractId;
        Type = type;
        TargetFacilityId = targetFacilityId;
        Premium = Math.Max(0.0, premium);
        CoverageAmount = Math.Max(0.0, coverageAmount);
        TriggerRatio = Math.Clamp(triggerRatio, 0.0, 1.0);
        ExpirationWave = expirationWave;
        PayOnceOnly = payOnceOnly;
        TriggerCount = 0;
        IsExpired = false;
    }
}