using UnityEngine;

public class UnitView : MonoBehaviour
{
    [Header("Optional HP Bar (Transform Scale X)")]
    [SerializeField] private Transform hpBarFill;

    public BattleUnit BoundUnit { get; private set; }

    public void Bind(BattleUnit unit)
    {
        BoundUnit = unit;
        SyncImmediate();
    }

    public void SyncImmediate()
    {
        if (BoundUnit == null) return;
        transform.position = new Vector3(BoundUnit.Position.x, BoundUnit.Position.y, transform.position.z);
        UpdateHpBar();
    }

    private void Update()
    {
        if (BoundUnit == null) return;

        if (!BoundUnit.IsAlive)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = new Vector3(BoundUnit.Position.x, BoundUnit.Position.y, transform.position.z);
        UpdateHpBar();
    }

    private void UpdateHpBar()
    {
        if (hpBarFill == null || BoundUnit.MaxHp <= 0f) return;
        float ratio = Mathf.Clamp01(BoundUnit.Hp / BoundUnit.MaxHp);
        Vector3 scale = hpBarFill.localScale;
        scale.x = ratio;
        hpBarFill.localScale = scale;
    }
}