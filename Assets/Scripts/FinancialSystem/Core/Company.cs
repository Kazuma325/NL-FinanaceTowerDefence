using System;
using System.Collections.Generic;

public enum CompanyType
{
    Government,      // 中央政府
    Manufacturer,    // 防衛施設製造会社
    ProducerCompany  // 資源生産会社
}

[Serializable]
public class Company
{
    public string CompanyId { get; private set; }
    public string DisplayName { get; private set; }
    public CompanyType Type { get; private set; }

    // 紐づく株式・債券ID
    public int StockId { get; set; } = -1;
    public int BondId { get; set; } = -1;

    // この会社に属する個別施設ID一覧
    public List<int> OwnedFacilityIds { get; private set; } = new List<int>();

    // 信用スプレッド（企業の財務健全性や施設破壊履歴に応じて変動）
    public double CreditSpread { get; set; } = 0.02;

    // 累計の施設破壊数（業績悪化の指標）
    public int DestroyedFacilityCount { get; set; } = 0;

    public Company(string companyId, string displayName, CompanyType type, double initialCreditSpread = 0.02)
    {
        CompanyId = companyId;
        DisplayName = displayName;
        Type = type;
        CreditSpread = Math.Max(0.0, initialCreditSpread);
    }

    public void RegisterFacility(int facilityId)
    {
        if (!OwnedFacilityIds.Contains(facilityId))
        {
            OwnedFacilityIds.Add(facilityId);
        }
    }

    public void MarkFacilityDestroyed(int facilityId)
    {
        if (OwnedFacilityIds.Remove(facilityId))
        {
            DestroyedFacilityCount++;
        }
    }
}