using System.Collections.Generic;
using UnityEngine;

public class Enemy : BattleUnit
{
    public EnemyTargetCategory TargetCategory { get; private set; }
    public float MoveSpeed { get; private set; }
    public float AttackRange { get; private set; }
    public float AttackDamage { get; private set; }
    public float AttackInterval { get; private set; }

    private float _cooldownTimer = 0f;
    private Facility _currentTarget = null;

    public Enemy(
        int id,
        EnemyTargetCategory targetCategory,
        float maxHp,
        Vector2 position,
        UnitDomain domain,
        TargetDomain attackTargetDomain,
        float moveSpeed = 1.5f,
        float attackRange = 0.8f,
        float attackDamage = 5f,
        float attackInterval = 1.2f)
        : base(id, maxHp, position, domain, attackTargetDomain)
    {
        TargetCategory = targetCategory;
        MoveSpeed = moveSpeed;
        AttackRange = attackRange;
        AttackDamage = attackDamage;
        AttackInterval = attackInterval;
    }

    public void Tick(float deltaTime, List<Facility> facilities, BattleManager battleManager)
    {
        if (!IsAlive) return;

        if (_cooldownTimer > 0f)
        {
            _cooldownTimer = Mathf.Max(0f, _cooldownTimer - deltaTime);
        }

        if (_currentTarget == null || !_currentTarget.IsAlive || !DomainUtility.CanTarget(AttackTargetDomain, _currentTarget.Domain))
        {
            _currentTarget = SelectTarget(facilities);
        }

        if (_currentTarget == null) return;

        Vector2 toTarget = _currentTarget.Position - Position;
        float dist = toTarget.magnitude;

        if (dist > AttackRange)
        {
            // ※将来的にA*等の経路探索と壁の完全閉塞判定に差し替える予定
            Vector2 dir = toTarget / dist;
            Position += dir * (MoveSpeed * deltaTime);
        }
        else if (_cooldownTimer <= 0f)
        {
            _cooldownTimer = AttackInterval;
            battleManager.ApplyDamageToFacility(_currentTarget, AttackDamage);
        }
    }

    private Facility SelectTarget(List<Facility> facilities)
    {
        switch (TargetCategory)
        {
            case EnemyTargetCategory.BaseOnly:
                return FindNearest(facilities, f => f.Type == FacilityType.Base);

            case EnemyTargetCategory.DefensePriority:
                return FindNearest(facilities, f => f.Type == FacilityType.Defense)
                    ?? FindNearest(facilities, f => f.Type != FacilityType.Wall);

            case EnemyTargetCategory.WallPriority:
                return FindNearest(facilities, f => f.Type == FacilityType.Wall)
                    ?? FindNearest(facilities, f => true);

            case EnemyTargetCategory.Indiscriminate:
            default:
                return FindNearest(facilities, f => f.Type != FacilityType.Wall)
                    ?? FindNearest(facilities, f => f.Type == FacilityType.Wall);
        }
    }

    private Facility FindNearest(List<Facility> facilities, System.Func<Facility, bool> predicate)
    {
        Facility best = null;
        float bestSqrDist = float.MaxValue;

        for (int i = 0; i < facilities.Count; i++)
        {
            Facility f = facilities[i];
            if (!f.IsAlive) continue;
            if (!DomainUtility.CanTarget(AttackTargetDomain, f.Domain)) continue;
            if (!predicate(f)) continue;

            float sqrDist = (f.Position - Position).sqrMagnitude;
            if (sqrDist < bestSqrDist)
            {
                bestSqrDist = sqrDist;
                best = f;
            }
        }
        return best;
    }
}