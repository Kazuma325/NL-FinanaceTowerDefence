using System.Collections.Generic;
using UnityEngine;

public class GameBootstrap : MonoBehaviour
{
    [Header("Initial Economy Settings")]
    [SerializeField] private double initialCash = 5000.0;
    [SerializeField] private float initialBaseHp = 500f;
    [SerializeField] private float initialResourceAmount = 50f;

    [Header("Initial Facilities")]
    [SerializeField] private bool spawnInitialBase = true;
    [SerializeField] private Vector2Int baseOriginCell = new Vector2Int(9, 6);
    [SerializeField] private Vector2Int baseGridSize = new Vector2Int(2, 2);

    [SerializeField] private bool spawnSampleDefense = true;
    [SerializeField] private Vector2Int defenseCell = new Vector2Int(7, 6);

    [Header("Optional Market Setup")]
    [SerializeField] private bool createSampleMarketData = true;

    private void Start()
    {
        SetupGameState();
        SetupInitialCompaniesAndMarket();
        SetupInitialFacilities();

        // 初回の価格履歴を記録（チャート用）
        PriceHistoryManager.Instance?.RecordSnapshot();

        Debug.Log("[GameBootstrap] テスト用初期データのセットアップが完了しました。");
    }

    private void SetupGameState()
    {
        if (GameManager.Instance == null)
        {
            Debug.LogWarning("[GameBootstrap] GameManager がシーンにありません。");
            return;
        }

        GameState state = GameManager.Instance.State;
        state.cash = initialCash;
        state.baseMaxHp = initialBaseHp;
        state.baseHp = initialBaseHp;
        state.currentWave = 1;
        state.currentPhase = GamePhase.Strategy;

        if (EconomyManager.Instance != null)
        {
            // 資源が0ならテスト用の初期量を入れる
            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
            {
                var resState = EconomyManager.Instance.GetResourceState(type);
                if (resState.amount <= 0f)
                {
                    resState.amount = initialResourceAmount;
                }
            }
        }
    }

    private void SetupInitialCompaniesAndMarket()
    {
        if (!createSampleMarketData) return;

        // 1. テスト企業を登録
        if (CompanyManager.Instance != null)
        {
            var gov = new Company("GOV", "中央政府", CompanyType.Government, 0.0);
            var defCo = new Company("DEF_CORP", "アーク防衛重工", CompanyType.Manufacturer, 0.02);
            CompanyManager.Instance.RegisterCompany(gov);
            CompanyManager.Instance.RegisterCompany(defCo);
        }

        // 2. テスト株式を登録（既存の StockMarketManager のAPIに合わせて調整してください）
        if (StockMarketManager.Instance != null && StockMarketManager.Instance.Stocks.Count == 0)
        {
            // ※ Stock クラスのコンストラクタや登録メソッド名が異なる場合は適宜修正してください
            int stockId = GameManager.Instance != null ? GameManager.Instance.State.IssueNextId() : 1001;
            var sampleStock = new Stock(stockId, "ARK", StockKind.Manufacturer, 100.0, 1000, -1);
            StockMarketManager.Instance.RegisterStock(sampleStock);

            Company defCo = CompanyManager.Instance?.GetCompany("DEF_CORP");
            if (defCo != null) defCo.StockId = stockId;
        }

        // 3. テスト債券を登録（既存の BondAndLoanManager のAPIに合わせて調整してください）
        if (BondAndLoanManager.Instance != null && BondAndLoanManager.Instance.Bonds.Count == 0)
        {
            int bondId = GameManager.Instance != null ? GameManager.Instance.State.IssueNextId() : 2001;
            var govBond = new Bond(bondId, "GOV-3Y", BondIssuerType.Government, -1, BondType.FixedMaturity, 1000.0, 0.03, 5);
            BondAndLoanManager.Instance.RegisterBond(govBond);
            Debug.Log("[GameBootstrap] サンプル市場データを作成しました。株式と債券が登録されました。");
        }
    }

    private void SetupInitialFacilities()
    {
        if (BattleManager.Instance == null || GameManager.Instance == null) return;

        Vector2 basePos = MapGridManager.Instance != null
            ? MapGridManager.Instance.CellAreaToWorldCenter(baseOriginCell, baseGridSize)
            : Vector2.zero;

        if (spawnInitialBase)
        {
            int baseId = GameManager.Instance.State.IssueNextId();
            var baseFacility = new Facility(
                baseId,
                FacilityType.Base,
                initialBaseHp,
                basePos,
                UnitDomain.Ground,
                TargetDomain.Both,
                range: 0f,
                attackDamage: 0f,
                attackInterval: 1f,
                aoeRadius: 0f,
                gridSize: baseGridSize
            );
            BattleManager.Instance.RegisterFacility(baseFacility);
        }

        if (spawnSampleDefense)
        {
            Vector2 defPos = MapGridManager.Instance != null
                ? MapGridManager.Instance.CellToWorldCenter(defenseCell)
                : new Vector2(-2f, 0f);

            int defId = GameManager.Instance.State.IssueNextId();
            var defFacility = new Facility(
                defId,
                FacilityType.Defense,
                120f,
                defPos,
                UnitDomain.Ground,
                TargetDomain.Both,
                range: 6f,
                attackDamage: 15f,
                attackInterval: 0.8f,
                aoeRadius: 0f,
                gridSize: Vector2Int.one
            );
            BattleManager.Instance.RegisterFacility(defFacility);
            CompanyManager.Instance?.LinkFacilityToCompany(defId, "DEF_CORP");
        }
    }
}