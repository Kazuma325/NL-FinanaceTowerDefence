using System;
using System.Collections.Generic;
using UnityEngine;

public class EconomyManager : MonoBehaviour
{
    public static EconomyManager Instance { get; private set; }

    // 各資源の状態（初期値は仮。後からScriptableObject等で注入可能）
    private readonly Dictionary<ResourceType, ResourceState> _resources = new Dictionary<ResourceType, ResourceState>();

    // 生産施設IDごとの生産設定（Facility側にフィールドを足すまでの最小管理）
    private readonly Dictionary<int, (ResourceType resourceType, float baseProduction)> _producerConfigs
        = new Dictionary<int, (ResourceType, float)>();

    // 資源量や価格が変化した時のUI更新用イベント
    public event Action<ResourceType> OnResourceChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        InitializeDefaultResources();
    }

    private void InitializeDefaultResources()
    {
        _resources[ResourceType.Wood] = new ResourceState(ResourceType.Wood, 100f, 10.0);
        _resources[ResourceType.Stone] = new ResourceState(ResourceType.Stone, 100f, 15.0);
        _resources[ResourceType.Metal] = new ResourceState(ResourceType.Metal, 50f, 25.0);
        _resources[ResourceType.Oil] = new ResourceState(ResourceType.Oil, 30f, 40.0);
    }

    public ResourceState GetResourceState(ResourceType type)
    {
        return _resources[type];
    }

    // --- 資源市場での手動売買 ---

    public bool BuyResource(ResourceType type, float amount)
    {
        if (amount <= 0f || GameManager.Instance == null) return false;

        ResourceState state = _resources[type];
        double cost = state.marketPrice * amount;

        if (GameManager.Instance.State.cash < cost) return false;

        GameManager.Instance.State.cash -= cost;
        state.Add(amount);
        OnResourceChanged?.Invoke(type);
        return true;
    }

    public bool SellResource(ResourceType type, float amount)
    {
        if (amount <= 0f || GameManager.Instance == null) return false;

        ResourceState state = _resources[type];
        if (!state.TryConsume(amount)) return false;

        double revenue = state.marketPrice * amount;
        GameManager.Instance.State.cash += revenue;
        OnResourceChanged?.Invoke(type);
        return true;
    }

    // --- 資源生産（Settlement時に1回だけ呼ぶ） ---

    public void RegisterProducerConfig(int facilityId, ResourceType type, float baseProduction)
    {
        _producerConfigs[facilityId] = (type, baseProduction);
    }

    public Dictionary<ResourceType, float> CalculateAndApplyProduction(List<Facility> facilities)
    {
        var gained = new Dictionary<ResourceType, float>
        {
            { ResourceType.Wood, 0f },
            { ResourceType.Stone, 0f },
            { ResourceType.Metal, 0f },
            { ResourceType.Oil, 0f }
        };

        for (int i = 0; i < facilities.Count; i++)
        {
            Facility f = facilities[i];
            if (f.Type != FacilityType.Producer || !f.IsAlive) continue;
            if (!_producerConfigs.TryGetValue(f.Id, out var config)) continue;

            // 確定仕様：生産量 = 基本生産量 × 現在HP / 最大HP
            float hpRatio = f.MaxHp > 0f ? Mathf.Clamp01(f.Hp / f.MaxHp) : 0f;
            float produced = config.baseProduction * hpRatio;
            if (produced <= 0f) continue;

            _resources[config.resourceType].Add(produced);
            gained[config.resourceType] += produced;
            OnResourceChanged?.Invoke(config.resourceType);
        }

        return gained;
    }

    // --- 施設の建設・修理・撤去 ---

    public bool TryConstructFacility(
        Facility facility,
        double cashCost,
        Dictionary<ResourceType, float> resourceCosts)
    {
        if (facility == null || GameManager.Instance == null || BattleManager.Instance == null)
            return false;

        // 1. 現金と資源が足りているか確認
        if (GameManager.Instance.State.cash < cashCost) return false;

        if (resourceCosts != null)
        {
            foreach (var kv in resourceCosts)
            {
                if (_resources[kv.Key].amount < kv.Value) return false;
            }
        }

        // 2. コストを消費
        GameManager.Instance.State.cash -= cashCost;
        if (resourceCosts != null)
        {
            foreach (var kv in resourceCosts)
            {
                _resources[kv.Key].TryConsume(kv.Value);
                OnResourceChanged?.Invoke(kv.Key);
            }
        }

        // 3. BattleManagerに登録（Strategy / Battle 両フェーズ対応）
        BattleManager.Instance.RegisterFacility(facility);

        // 4. 建設した施設の株式を市場に自動上場
        if (StockMarketManager.Instance != null && facility.Type != FacilityType.Base)
        {
            if (StockMarketManager.Instance.GetStockByFacilityId(facility.Id) == null)
            {
                int stockId = GameManager.Instance.State.IssueNextId();
                string prefix = facility.Type.ToString().Substring(0, Mathf.Min(3, facility.Type.ToString().Length)).ToUpper();
                string symbol = $"{prefix}-{facility.Id}";
                double initialPrice = Math.Max(10.0, cashCost);

                var facilityStock = new Stock(
                    stockId,
                    symbol,
                    StockKind.Facility, // ※ StockKind に Facility 等がある場合はそちらに変更
                    initialPrice,
                    1000,
                    facility.Id
                );
                StockMarketManager.Instance.RegisterStock(facilityStock);
            }
        }

        return true;
    }

    public bool TryRepairFacility(Facility facility, float repairAmount, double costPerHp)
    {
        if (facility == null || repairAmount <= 0f || GameManager.Instance == null)
            return false;

        float missingHp = facility.MaxHp - facility.Hp;
        if (missingHp <= 0f) return false;

        float actualRepair = Mathf.Min(repairAmount, missingHp);
        double totalCost = actualRepair * costPerHp;

        // 確定仕様：修理費用は現金のみで支払う
        if (GameManager.Instance.State.cash < totalCost) return false;

        GameManager.Instance.State.cash -= totalCost;
        facility.Repair(actualRepair);
        return true;
    }

    public bool RemoveFacility(Facility facility)
    {
        if (facility == null || BattleManager.Instance == null) return false;

        _producerConfigs.Remove(facility.Id);
        return BattleManager.Instance.RemoveFacility(facility);
    }
}