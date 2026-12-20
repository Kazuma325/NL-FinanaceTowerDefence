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

    // 経路キャッシュ
    private List<Vector2Int> _currentPath;
    private int _pathIndex;
    private float _repathTimer;
    private const float RepathInterval = 0.5f;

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
            MoveToward(_currentTarget.Position, deltaTime, _currentTarget.Id);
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

    public void MoveToward(Vector2 targetWorldPos, float deltaTime, int targetFacilityId = -1)
    {
        if (!IsAlive) return;
        Debug.Log("Move");

        // 空中敵は障害物を無視して直線移動
        if (Domain == UnitDomain.Air || MapGridManager.Instance == null)
        {
            MoveStraight(targetWorldPos, deltaTime);
            return;
        }

        // 陸上敵は一定間隔でA*経路を再計算
        _repathTimer -= deltaTime;
        if (_currentPath == null || _pathIndex >= _currentPath.Count || _repathTimer <= 0f)
        {
            _repathTimer = RepathInterval;
            Vector2Int startCell = MapGridManager.Instance.WorldToCell(Position);
            Vector2Int goalCell = MapGridManager.Instance.WorldToCell(targetWorldPos);

            // 目標セルに施設がある場合は、その施設IDを通過許可にして経路探索
            _currentPath = Pathfinding.FindPath(startCell, goalCell, MapGridManager.Instance, targetFacilityId);
            _pathIndex = 0;

            // 経路が見つからない（壁で完全閉塞など）場合は直線移動で壁に近づく
            if (_currentPath == null || _currentPath.Count == 0)
            {
                MoveStraight(targetWorldPos, deltaTime);
                return;
            }

            _pathIndex = _currentPath.Count > 1 ? 1 : 0; // 最初のセルは現在位置なので、次のセルから移動開始
        }

        // 経路上の次のセル中心へ移動
        Vector2 nextWaypoint = MapGridManager.Instance.CellToWorldCenter(_currentPath[_pathIndex]);
        float dist = Vector2.Distance(Position, nextWaypoint);

        if (dist <= 0.1f)
        {
            _pathIndex++;
            if (_pathIndex >= _currentPath.Count)
            {
                MoveStraight(targetWorldPos, deltaTime);
                return;
            }
            nextWaypoint = MapGridManager.Instance.CellToWorldCenter(_currentPath[_pathIndex]);
        }

        MoveStraight(nextWaypoint, deltaTime);
    }

    private void MoveStraight(Vector2 destination, float deltaTime)
    {
        Vector2 dir = (destination - Position);
        float dist = dir.magnitude;
        if (dist <= 0.001f) return;

        float step = MoveSpeed * deltaTime;
        Position += dir.normalized * Mathf.Min(step, dist);
    }

    // 施設が建設・破壊された時に経路を即座に再計算させるためのヘルパー
    public void InvalidatePath()
    {
        _currentPath = null;
        _repathTimer = 0f;
    }
}