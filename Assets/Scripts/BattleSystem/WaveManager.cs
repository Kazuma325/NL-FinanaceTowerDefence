using UnityEngine;

public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    // スポーン中、または未スポーンの敵がまだ残っているか
    public bool HasRemainingSpawns => _isSpawning || _enemiesToSpawn > 0;

    [Header("Spawn Settings (暫定・後からWaveData/SOへ移行)")]
    [SerializeField] private int baseEnemyCount = 5;
    [SerializeField] private int enemiesPerWave = 3;
    [SerializeField] private float spawnInterval = 2.0f;
    [SerializeField] private float spawnRadiusFromCenter = 8.0f;

    [Header("Enemy Base Stats (暫定)")]
    [SerializeField] private float baseEnemyHp = 30f;
    [SerializeField] private float baseEnemyDamage = 6f;
    [SerializeField] private float baseEnemySpeed = 1.6f;

    private int _enemiesToSpawn = 0;
    private float _spawnTimer = 0f;
    private bool _isSpawning = false;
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
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
        }
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        if (phase == GamePhase.Battle)
        {
            int wave = GameManager.Instance != null ? GameManager.Instance.State.currentWave : 1;
            _enemiesToSpawn = baseEnemyCount + (wave - 1) * enemiesPerWave;
            _spawnTimer = 0.2f; // 開幕直後に最初の敵を出す
            _isSpawning = true;
        }
        else
        {
            _isSpawning = false;
            _enemiesToSpawn = 0;
        }
    }

    private void Update()
    {
        if (!_isSpawning || _enemiesToSpawn <= 0) return;

        _spawnTimer -= Time.deltaTime;
        if (_spawnTimer <= 0f)
        {
            _spawnTimer = spawnInterval;
            SpawnWaveEnemy();
            _enemiesToSpawn--;
            if (_enemiesToSpawn <= 0)
            {
                _isSpawning = false;
            }
        }
    }

    private void SpawnWaveEnemy()
    {
        if (GameManager.Instance == null || BattleManager.Instance == null) return;

        int wave = GameManager.Instance.State.currentWave;
        float scale = 1.0f + (wave - 1) * 0.15f; // エンドレスにも対応する暫定成長式

        // マップ外周からランダムな角度でスポーン
        float angle = Random.Range(0f, Mathf.PI * 2f);
        Vector2 spawnPos = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * spawnRadiusFromCenter;

        // カテゴリ・属性をランダムに割り当て（テスト用）
        EnemyTargetCategory category = (EnemyTargetCategory)Random.Range(0, 4);
        UnitDomain domain = Random.value < 0.2f ? UnitDomain.Air : UnitDomain.Ground;

        int id = GameManager.Instance.State.IssueNextId();
        var enemy = new Enemy(
            id,
            category,
            baseEnemyHp * scale,
            spawnPos,
            domain,
            TargetDomain.Both,
            baseEnemySpeed,
            0.9f,
            baseEnemyDamage * scale,
            1.2f
        );

        BattleManager.Instance.SpawnEnemy(enemy);
        Debug.Log($"Spawned Enemy ID: {id}, Category: {category}, Domain: {domain}, HP: {enemy.Hp}, Damage: {enemy.AttackDamage}, Speed: {enemy.MoveSpeed}");
    }
}