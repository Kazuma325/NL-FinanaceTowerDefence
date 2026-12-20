using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public struct InitialResourceEntry
{
    public ResourceType type;
    public float initialAmount;
    public double initialPrice;
}

[CreateAssetMenu(fileName = "MarketConfigData", menuName = "Game/Data/Market Config Data")]
public class MarketConfigData : ScriptableObject
{
    [Header("Initial Resources")]
    public List<InitialResourceEntry> initialResources = new List<InitialResourceEntry>();

    [Header("Market Update")]
    public float marketUpdateInterval = 1.0f;
    public double baseStockVolatility = 0.02;
    public double baseResourceVolatility = 0.015;

    [Header("Interest & Margin")]
    public double baseGovernmentRate = 0.03;
    public double loanSpreadOverGov = 0.05;
    public double baseLoanLimitPerWave = 500.0;
    public double maxLeverage = 3.0;
    public double maintenanceMarginRate = 1.0;
}