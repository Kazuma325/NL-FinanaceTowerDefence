using UnityEngine;

public abstract class BattleUnit
{
    public int Id { get; protected set; }
    public float Hp { get; protected set; }
    public float MaxHp { get; protected set; }
    public Vector2 Position { get; set; }

    public UnitDomain Domain { get; protected set; }
    public TargetDomain AttackTargetDomain { get; protected set; }

    public bool IsAlive => Hp > 0f;

    protected BattleUnit(
        int id,
        float maxHp,
        Vector2 position,
        UnitDomain domain,
        TargetDomain attackTargetDomain)
    {
        Id = id;
        MaxHp = maxHp;
        Hp = maxHp;
        Position = position;
        Domain = domain;
        AttackTargetDomain = attackTargetDomain;
    }

    public virtual void TakeDamage(float amount)
    {
        if (!IsAlive || amount <= 0f) return;
        Hp = Mathf.Max(0f, Hp - amount);
    }

    public virtual void Repair(float amount)
    {
        if (amount <= 0f) return;
        Hp = Mathf.Min(MaxHp, Hp + amount);
    }
}