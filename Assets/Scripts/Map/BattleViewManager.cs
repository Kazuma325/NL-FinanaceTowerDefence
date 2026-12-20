using System.Collections.Generic;
using UnityEngine;

public class BattleViewManager : MonoBehaviour
{
    public static BattleViewManager Instance { get; private set; }

    [Header("Facility Prefabs")]
    [SerializeField] private UnitView basePrefab;
    [SerializeField] private UnitView defensePrefab;
    [SerializeField] private UnitView wallPrefab;
    [SerializeField] private UnitView producerPrefab;

    [Header("Enemy Prefab (暫定共通)")]
    [SerializeField] private UnitView defaultEnemyPrefab;

    [Header("Parents")]
    [SerializeField] private Transform facilityRoot;
    [SerializeField] private Transform enemyRoot;

    private readonly Dictionary<int, UnitView> _facilityViews = new Dictionary<int, UnitView>();
    private readonly Dictionary<int, UnitView> _enemyViews = new Dictionary<int, UnitView>();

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
        if(BattleManager.Instance != null)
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
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnFacilityRegistered += HandleFacilityRegistered;
            BattleManager.Instance.OnFacilityRemoved += HandleFacilityRemoved;
            BattleManager.Instance.OnFacilityDestroyed += HandleFacilityDestroyed;
            BattleManager.Instance.OnEnemySpawned += HandleEnemySpawned;
            BattleManager.Instance.OnEnemyKilled += HandleEnemyKilled;
        }
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged += HandlePhaseChanged;
        }
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        if (BattleManager.Instance != null)
        {
            BattleManager.Instance.OnFacilityRegistered -= HandleFacilityRegistered;
            BattleManager.Instance.OnFacilityRemoved -= HandleFacilityRemoved;
            BattleManager.Instance.OnFacilityDestroyed -= HandleFacilityDestroyed;
            BattleManager.Instance.OnEnemySpawned -= HandleEnemySpawned;
            BattleManager.Instance.OnEnemyKilled -= HandleEnemyKilled;
        }
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
        }
        _isSubscribed = false;
    }

    private void HandleFacilityRegistered(Facility facility)
    {
        if (facility == null || _facilityViews.ContainsKey(facility.Id)) return;

        UnitView prefab = GetFacilityPrefab(facility.Type);
        if (prefab == null) return;

        UnitView view = Instantiate(prefab, facility.Position, Quaternion.identity, facilityRoot);
        view.Bind(facility);
        _facilityViews[facility.Id] = view;

        // HandleFacilityRegistered 内を修正
        if (MapGridManager.Instance != null)
        {
            // 中心座標から左下の基準セルを逆算
            Vector2 bottomLeftWorld = facility.Position - new Vector2(
                (facility.GridSize.x - 1) * 0.5f * MapGridManager.Instance.CellSize,
                (facility.GridSize.y - 1) * 0.5f * MapGridManager.Instance.CellSize
            );
            Vector2Int originCell = MapGridManager.Instance.WorldToCell(bottomLeftWorld);
            MapGridManager.Instance.TryOccupyCells(originCell, facility.GridSize, facility.Id);
        }
    }

    private void HandleFacilityRemoved(Facility facility)
    {
        RemoveFacilityView(facility);
    }

    private void HandleFacilityDestroyed(Facility facility)
    {
        RemoveFacilityView(facility);
    }

    private void RemoveFacilityView(Facility facility)
    {
        if (facility == null) return;

        if (MapGridManager.Instance != null)
        {
            MapGridManager.Instance.ReleaseByFacilityId(facility.Id);
        }

        if (_facilityViews.TryGetValue(facility.Id, out UnitView view))
        {
            if (view != null) Destroy(view.gameObject);
            _facilityViews.Remove(facility.Id);
        }
    }

    private void HandleEnemySpawned(Enemy enemy)
    {
        if (enemy == null || defaultEnemyPrefab == null || _enemyViews.ContainsKey(enemy.Id)) return;

        UnitView view = Instantiate(defaultEnemyPrefab, enemy.Position, Quaternion.identity, enemyRoot);
        view.Bind(enemy);
        _enemyViews[enemy.Id] = view;
    }

    private void HandleEnemyKilled(Enemy enemy, Facility killer)
    {
        if (enemy == null) return;
        if (_enemyViews.TryGetValue(enemy.Id, out UnitView view))
        {
            if (view != null) Destroy(view.gameObject);
            _enemyViews.Remove(enemy.Id);
        }
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        // Battle終了時は残存敵の見た目を一括クリア
        if (phase != GamePhase.Battle)
        {
            foreach (var view in _enemyViews.Values)
            {
                if (view != null) Destroy(view.gameObject);
            }
            _enemyViews.Clear();
        }
    }

    private UnitView GetFacilityPrefab(FacilityType type)
    {
        return type switch
        {
            FacilityType.Base => basePrefab,
            FacilityType.Defense => defensePrefab,
            FacilityType.Wall => wallPrefab,
            FacilityType.Producer => producerPrefab,
            _ => defensePrefab
        };
    }
}