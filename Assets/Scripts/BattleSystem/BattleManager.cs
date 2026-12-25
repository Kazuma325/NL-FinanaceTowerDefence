using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.EventSystems.EventTrigger;

public class BattleManager : MonoBehaviour
{
    public static BattleManager Instance { get; private set; }

    [Header("Wave Settings (暫定)")]
    [SerializeField] private int waveDurationSeconds = 60;

    public List<Facility> Facilities { get; private set; } = new List<Facility>();
    public List<Enemy> Enemies { get; private set; } = new List<Enemy>();

    public float RemainingTime { get; private set; }
    public bool IsBattleRunning { get; private set; }

    public int WaveDurationSeconds => waveDurationSeconds;

    // 今後のMarket / Result / Settlement連動用イベント
    public event Action<Enemy, Facility> OnEnemyKilled;
    public event Action<Facility, float> OnFacilityDamaged;
    public event Action<Facility> OnFacilityDestroyed;
    // イベント定義に追記
    public event Action<Facility> OnFacilityRegistered;
    public event Action<Facility> OnFacilityRemoved;
    public event Action<Enemy> OnEnemySpawned;
    
    private Facility _baseFacility;
    private bool _hasSpawnedAnyEnemy = false;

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
        if (GameManager.Instance != null)
        {
            SubscribeEvents();
        }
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
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
        }
        _isSubscribed = false;
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.Battle)
        {
            BeginBattle();
        }
        else
        {
            IsBattleRunning = false;
            Enemies.Clear(); // 残存敵は次ウェーブへ引き継がない
        }
    }

    public void RegisterFacility(Facility facility)
    {
        if (facility == null || Facilities.Contains(facility)) return;
        Facilities.Add(facility);
        Facilities.Sort((a, b) => a.Id.CompareTo(b.Id)); // 常にID昇順を維持

        if (facility.Type == FacilityType.Base)
        {
            _baseFacility = facility;
        }

        // RegisterFacility の末尾に追記
        OnFacilityRegistered?.Invoke(facility);
    }

    public void SpawnEnemy(Enemy enemy)
    {
        if (enemy == null) return;
        Enemies.Add(enemy);
        _hasSpawnedAnyEnemy = true;

        // SpawnEnemy の末尾に追記
        OnEnemySpawned?.Invoke(enemy);
    }

    private void BeginBattle()
    {
        RemainingTime = waveDurationSeconds;
        _hasSpawnedAnyEnemy = false;
        IsBattleRunning = true;
    }

    private void Update()
    {
        if (!IsBattleRunning) return;

        float dt = Time.deltaTime;
        RemainingTime -= dt;

        // 1. 施設のクールダウン更新 & 施設ID昇順で攻撃実行
        for (int i = 0; i < Facilities.Count; i++)
        {
            Facility f = Facilities[i];
            f.TickCooldown(dt);
            f.TryExecuteAttack(Enemies, this);
        }

        // 2. 敵の移動・攻撃
        for (int i = 0; i < Enemies.Count; i++)
        {
            Enemies[i].Tick(dt, Facilities, this);
        }

        // 3. 死亡した敵をリストから除外
        Enemies.RemoveAll(e => !e.IsAlive);

        // 4. 終了条件3種のチェック
        CheckBattleEndConditions();
    }

    public void ApplyDamageToEnemy(Facility attacker, Enemy target, float damage)
    {
        if (target == null || !target.IsAlive) return;

        target.TakeDamage(damage);

        // 敵のHPを0にした最後の攻撃を行った施設のみ撃破イベントを発火
        if (!target.IsAlive)
        {
            OnEnemyKilled?.Invoke(target, attacker);
        }
    }

    public void ApplyDamageToFacility(Facility target, float damage)
    {
        if (target == null || !target.IsAlive) return;

        target.TakeDamage(damage);
        OnFacilityDamaged?.Invoke(target, damage);

        if (!target.IsAlive)
        {
            OnFacilityDestroyed?.Invoke(target);
        }
    }

    // 撤去時用にメソッドを1つ追記（EconomyManager.RemoveFacility から呼ぶと確実）
    public bool RemoveFacility(Facility facility)
    {
        if (facility == null) return false;
        bool removed = Facilities.Remove(facility);
        if (removed)
        {
            OnFacilityRemoved?.Invoke(facility);
        }
        return removed;
    }

    private void CheckBattleEndConditions()
    {
        // 条件1: 中央基地HPが0 → 失敗（即座にBattle終了）
        if (_baseFacility != null && !_baseFacility.IsAlive)
        {
            FinishBattle(isBaseDestroyed: true);
            return;
        }

        // 条件2: 制限時間終了・基地生存 → 成功
        if (RemainingTime <= 0f)
        {
            FinishBattle(isBaseDestroyed: false);
            return;
        }

        // 条件3: スポーンがすべて完了しており、かつ全敵撃破・基地生存 → 成功
        bool allSpawned = WaveManager.Instance == null || !WaveManager.Instance.HasRemainingSpawns;
        if (_hasSpawnedAnyEnemy && allSpawned && Enemies.Count == 0)
        {
            FinishBattle(isBaseDestroyed: false);
        }
    }

    private void FinishBattle(bool isBaseDestroyed)
    {
        IsBattleRunning = false;
        Enemies.Clear();
        GameManager.Instance.EndBattle(isBaseDestroyed);
    }
}