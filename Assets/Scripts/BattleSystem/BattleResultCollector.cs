using System.Collections.Generic;
using UnityEngine;

public class BattleResultSummary
{
    public int Wave;
    public bool IsBaseDestroyed;
    public int TotalEnemiesKilled;
    public float TotalFacilityDamageTaken;
    public List<int> DestroyedFacilityIds = new List<int>();
    public Dictionary<int, int> KillsByFacilityId = new Dictionary<int, int>();

    public int GetTopKillerFacilityId()
    {
        int bestId = -1;
        int bestKills = 0;
        foreach (var kv in KillsByFacilityId)
        {
            if (kv.Value > bestKills)
            {
                bestKills = kv.Value;
                bestId = kv.Key;
            }
        }
        return bestId;
    }
}

public class BattleResultCollector : MonoBehaviour
{
    public static BattleResultCollector Instance { get; private set; }

    public BattleResultSummary LastSummary { get; private set; }

    private BattleResultSummary _current;
    private bool _isSubscribed = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void Start()
    {
        SubscribeEvents();
    }

    private void SubscribeEvents()
    {
        if (_isSubscribed) return;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged += HandlePhaseChanged;
        }
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnEnemyKilled += HandleEnemyKilled;
            BattleManager.Instance.OnFacilityDamaged += HandleFacilityDamaged;
            BattleManager.Instance.OnFacilityDestroyed += HandleFacilityDestroyed;
        }
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
        }
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnEnemyKilled -= HandleEnemyKilled;
            BattleManager.Instance.OnFacilityDamaged -= HandleFacilityDamaged;
            BattleManager.Instance.OnFacilityDestroyed -= HandleFacilityDestroyed;
        }
        _isSubscribed = false;
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.Battle)
        {
            _current = new BattleResultSummary
            {
                Wave = GameManager.Instance != null ? GameManager.Instance.State.currentWave : 1
            };
        }
        else if (_current != null)
        {
            _current.IsBaseDestroyed = GameManager.Instance != null && GameManager.Instance.State.baseHp <= 0f;
            LastSummary = _current;
            _current = null;
        }
    }

    private void HandleEnemyKilled(Enemy enemy, Facility killer)
    {
        if (_current == null) return;
        _current.TotalEnemiesKilled++;

        if (killer != null)
        {
            if (_current.KillsByFacilityId.ContainsKey(killer.Id))
                _current.KillsByFacilityId[killer.Id]++;
            else
                _current.KillsByFacilityId[killer.Id] = 1;
        }
    }

    private void HandleFacilityDamaged(Facility facility, float damage)
    {
        if (_current == null) return;
        _current.TotalFacilityDamageTaken += damage;
    }

    private void HandleFacilityDestroyed(Facility facility)
    {
        if (_current == null || facility == null) return;
        if (!_current.DestroyedFacilityIds.Contains(facility.Id))
        {
            _current.DestroyedFacilityIds.Add(facility.Id);
        }
    }
}