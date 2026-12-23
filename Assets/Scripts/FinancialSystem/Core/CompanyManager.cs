using System;
using System.Collections.Generic;
using UnityEngine;

public class CompanyManager : MonoBehaviour
{
    public static CompanyManager Instance { get; private set; }

    [Header("Impact Settings (暫定)")]
    [SerializeField] private double spreadIncreaseOnFacilityDestroy = 0.02; // 施設1つ破壊ごとの信用スプレッド上昇
    [SerializeField] private double stockDropRatioOnFacilityDestroy = 0.05;   // 施設1つ破壊ごとの企業株価下落率

    private readonly Dictionary<string, Company> _companies = new Dictionary<string, Company>();
    private readonly Dictionary<int, string> _facilityToCompany = new Dictionary<int, string>();
    private bool _isSubscribed = false;

    public IReadOnlyDictionary<string, Company> Companies => _companies;

    public event Action<Company> OnCompanyUpdated;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void Start()
    {
        SubscribeEvents();
    }

    private void SubscribeEvents()
    {
        if (_isSubscribed) return;
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnFacilityDestroyed += HandleFacilityDestroyed;
        }
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnFacilityDestroyed -= HandleFacilityDestroyed;
        }
        _isSubscribed = false;
    }

    public Company RegisterCompany(Company company)
    {
        if (company == null || string.IsNullOrEmpty(company.CompanyId)) return null;
        _companies[company.CompanyId] = company;
        OnCompanyUpdated?.Invoke(company);
        return company;
    }

    public Company GetCompany(string companyId)
    {
        if (string.IsNullOrEmpty(companyId)) return null;
        return _companies.TryGetValue(companyId, out Company c) ? c : null;
    }

    // 施設と企業を紐づける
    public void LinkFacilityToCompany(int facilityId, string companyId)
    {
        if (!_companies.TryGetValue(companyId, out Company company)) return;
        company.RegisterFacility(facilityId);
        _facilityToCompany[facilityId] = companyId;
    }

    private void HandleFacilityDestroyed(Facility facility)
    {
        if (facility == null) return;
        if (!_facilityToCompany.TryGetValue(facility.Id, out string companyId)) return;
        if (!_companies.TryGetValue(companyId, out Company company)) return;

        _facilityToCompany.Remove(facility.Id);
        company.MarkFacilityDestroyed(facility.Id);

        // 企業への影響：信用スプレッドが上昇し、株価が少し下がる（0にはならない）
        company.CreditSpread += spreadIncreaseOnFacilityDestroy;

        if (company.StockId >= 0 && StockMarketManager.Instance != null)
        {
            if (StockMarketManager.Instance.Stocks.TryGetValue(company.StockId, out Stock stock) && stock.IsTradable)
            {
                double newPrice = stock.CurrentPrice * (1.0 - stockDropRatioOnFacilityDestroy);
                stock.SetPrice(newPrice);
            }
        }

        OnCompanyUpdated?.Invoke(company);
    }
}