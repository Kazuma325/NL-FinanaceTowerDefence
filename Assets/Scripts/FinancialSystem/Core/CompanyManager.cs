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
    private readonly Dictionary<string, int> _companyHeadquarters = new Dictionary<string, int>();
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
            _isSubscribed = true;
        }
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

    // ★ 追加：本社を登録する
    public void RegisterHeadquarters(string companyId, int facilityId)
    {
        if (string.IsNullOrEmpty(companyId)) return;

        // ★ もし会社がまだ _companies に未登録なら自動登録する
        if (!_companies.TryGetValue(companyId, out Company company))
        {
            company = new Company(companyId, companyId, CompanyType.Manufacturer);
            RegisterCompany(company);
        }

        _companyHeadquarters[companyId] = facilityId;
        LinkFacilityToCompany(facilityId, companyId);

        if (BondAndLoanManager.Instance != null)
        {
            BondAndLoanManager.Instance.IssueCompanyBond(company);
            Debug.Log($"Issued bond for company {companyId} upon registering headquarters at facility {facilityId}");
        }

        OnCompanyUpdated?.Invoke(company);
        Debug.Log($"Registered headquarters for company {companyId} at facility {facilityId}");
    }

    // ★ 追加：その会社の本社が現在マップ上に存在（生存）しているか
    public bool HasHeadquarters(string companyId)
    {
        if (string.IsNullOrEmpty(companyId)) return false;
        if (!_companyHeadquarters.TryGetValue(companyId, out int hqId)) return false;

        if (BattleManager.Instance == null) return false;
        for (int i = 0; i < BattleManager.Instance.Facilities.Count; i++)
        {
            var f = BattleManager.Instance.Facilities[i];
            if (f.Id == hqId && f.IsAlive) return true;
        }
        return false;
    }

    private void HandleFacilityDestroyed(Facility facility)
    {
        if (facility == null) return;
        if (!_facilityToCompany.TryGetValue(facility.Id, out string companyId)) return;
        if (!_companies.TryGetValue(companyId, out Company company)) return;

        _facilityToCompany.Remove(facility.Id);
        if (_companyHeadquarters.TryGetValue(companyId, out int hqId) && hqId == facility.Id)
        {
            _companyHeadquarters.Remove(companyId);
        }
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