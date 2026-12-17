using System;
using UnityEngine;

[Serializable]
public class ResourceState
{
    public ResourceType type;
    public float amount;       // 保有量（上限なし）
    public double marketPrice; // 現在の市場価格（常に0より大きい値）

    public ResourceState(ResourceType type, float initialAmount, double initialPrice)
    {
        this.type = type;
        this.amount = Mathf.Max(0f, initialAmount);
        this.marketPrice = Math.Max(0.01, initialPrice);
    }

    public void Add(float delta)
    {
        if (delta <= 0f) return;
        amount += delta;
    }

    public bool TryConsume(float delta)
    {
        if (delta <= 0f) return true;
        if (amount < delta) return false;
        amount -= delta;
        return true;
    }

    public void SetPrice(double newPrice)
    {
        // 確定仕様：価格は0以下にならない（最低価格は0より大きい値）
        marketPrice = Math.Max(0.01, newPrice);
    }
}