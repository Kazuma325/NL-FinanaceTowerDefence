using System.Collections.Generic;
using UnityEngine;

public class Facility : BattleUnit
{
    public FacilityType Type { get; private set; }
    public float Range { get; private set; }
    public float AttackDamage { get; private set; }
    public float AttackInterval { get; private set; }
    public float AoeRadius { get; private set; } // 0なら単体攻撃
    public Vector2Int GridSize { get; private set; } = Vector2Int.one;

    private float _cooldownTimer = 0f;
    public Enemy CurrentTarget { get; private set; } = null;

    public Facility(
    int id,
    FacilityType type,
    float maxHp,
    Vector2 position,
    UnitDomain domain,
    TargetDomain attackTargetDomain,
    float range = 5f,
    float attackDamage = 10f,
    float attackInterval = 1f,
    float aoeRadius = 0f,
    Vector2Int? gridSize = null)
    : base(id, maxHp, position, domain, attackTargetDomain)
    {
        Type = type;
        Range = range;
        AttackDamage = attackDamage;
        AttackInterval = attackInterval;
        AoeRadius = aoeRadius;
        GridSize = gridSize ?? Vector2Int.one;
    }

    public void TickCooldown(float deltaTime)
    {
        if (_cooldownTimer > 0f)
        {
            _cooldownTimer = Mathf.Max(0f, _cooldownTimer - deltaTime);
        }
    }

    // BattleManagerから施設ID昇順で呼ばれる
    public void TryExecuteAttack(List<Enemy> enemies, BattleManager battleManager)
    {
        if (!IsAlive || AttackDamage <= 0f || _cooldownTimer > 0f) return;

        // 5項目チェック：1.攻撃元生存 2.対象存在 3.対象生存 4.射程内 5.攻撃可能属性
        if (!IsValidTarget(CurrentTarget))
        {
            CurrentTarget = SelectTarget(enemies);
        }

        // 攻撃可能な対象が存在しなければ攻撃せず、攻撃間隔も消費しない
        if (CurrentTarget == null) return;

        // ダメージ確定時点から攻撃間隔を計測
        _cooldownTimer = AttackInterval;

        if (AoeRadius > 0f)
        {
            Vector2 center = CurrentTarget.Position;
            float sqrRadius = AoeRadius * AoeRadius;

            // AoE内の敵に同一ダメージを一括適用（撃破処理は敵ごと）
            for (int i = 0; i < enemies.Count; i++)
            {
                Enemy enemy = enemies[i];
                if (!enemy.IsAlive) continue;
                if (!DomainUtility.CanTarget(AttackTargetDomain, enemy.Domain)) continue;

                if ((enemy.Position - center).sqrMagnitude <= sqrRadius)
                {
                    battleManager.ApplyDamageToEnemy(this, enemy, AttackDamage);
                }
            }
        }
        else
        {
            battleManager.ApplyDamageToEnemy(this, CurrentTarget, AttackDamage);
        }
    }

    private bool IsValidTarget(Enemy target)
    {
        if (!IsAlive) return false;                              // 1. 攻撃元生存
        if (target == null) return false;                        // 2. 対象存在
        if (!target.IsAlive) return false;                       // 3. 対象生存
        if ((target.Position - Position).sqrMagnitude > Range * Range) return false; // 4. 射程内
        if (!DomainUtility.CanTarget(AttackTargetDomain, target.Domain)) return false; // 5. 属性一致
        return true;
    }

    private Enemy SelectTarget(List<Enemy> enemies)
    {
        Enemy best = null;
        float bestSqrDist = float.MaxValue;
        float sqrRange = Range * Range;

        for (int i = 0; i < enemies.Count; i++)
        {
            Enemy candidate = enemies[i];
            if (!candidate.IsAlive) continue;
            if (!DomainUtility.CanTarget(AttackTargetDomain, candidate.Domain)) continue;

            float sqrDist = (candidate.Position - Position).sqrMagnitude;
            if (sqrDist <= sqrRange && sqrDist < bestSqrDist)
            {
                bestSqrDist = sqrDist;
                best = candidate;
            }
        }
        return best;
    }
}