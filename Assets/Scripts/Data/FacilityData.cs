using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct ResourceCostEntry
{
    public ResourceType type;
    public float amount;
}

[CreateAssetMenu(fileName = "FacilityData", menuName = "Game/Data/Facility Data")]
public class FacilityData : ScriptableObject
{
    [Header("Identity")]
    public string facilityId;
    public string displayName;
    public FacilityType facilityType;
    public UnitView prefab;

    [Header("Grid & Domain")]
    public Vector2Int gridSize = Vector2Int.one;
    public UnitDomain domain = UnitDomain.Ground;
    public TargetDomain attackTargetDomain = TargetDomain.Ground;

    [Header("Combat Stats")]
    public float maxHp = 100f;
    public float range = 5f;
    public float attackDamage = 10f;
    public float attackInterval = 1.0f;
    public float aoeRadius = 0f;

    [Header("Economy & Construction")]
    public double cashCost = 100.0;
    public List<ResourceCostEntry> resourceCosts = new List<ResourceCostEntry>();
    public double repairCostPerHp = 1.0;

    [Header("Producer Settings (FacilityType.Producer のみ)")]
    public ResourceType producedResource = ResourceType.Wood;
    public float baseProductionPerWave = 10f;

    [Header("Stock & Company (任意)")]
    public string manufacturerCompanyId;
    public double initialStockPrice = 100.0;
    public int issuedShares = 1000;

    public Dictionary<ResourceType, float> BuildResourceCostDictionary()
    {
        var dict = new Dictionary<ResourceType, float>();
        foreach (var entry in resourceCosts)
        {
            if (dict.ContainsKey(entry.type))
                dict[entry.type] += entry.amount;
            else
                dict[entry.type] = entry.amount;
        }
        return dict;
    }
}