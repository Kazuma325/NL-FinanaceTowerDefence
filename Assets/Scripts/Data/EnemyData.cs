using UnityEngine;

[CreateAssetMenu(fileName = "EnemyData", menuName = "Game/Data/Enemy Data")]
public class EnemyData : ScriptableObject
{
    [Header("Identity")]
    public string enemyId;
    public string displayName;
    public EnemyTargetCategory targetCategory;
    public UnitView prefab;

    [Header("Domain")]
    public UnitDomain domain = UnitDomain.Ground;
    public TargetDomain attackTargetDomain = TargetDomain.Both;

    [Header("Combat Stats")]
    public float maxHp = 30f;
    public float moveSpeed = 1.6f;
    public float attackRange = 0.9f;
    public float attackDamage = 6f;
    public float attackInterval = 1.2f;

    [Header("Economy Impact")]
    public double killCashReward = 10.0;
    public double killResourceSupplyDrop = -0.005;
}