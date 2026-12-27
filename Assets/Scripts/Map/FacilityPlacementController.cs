using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class FacilityPlacementController : MonoBehaviour
{
    public static FacilityPlacementController Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Camera targetCamera;
    [SerializeField] private GameObject placementGhost; // 配置先プレビュー用の半透明オブジェクト（任意）

    [Header("Ghost Colors (任意)")]
    [SerializeField] private Color validColor = new Color(0f, 1f, 0f, 0.5f);
    [SerializeField] private Color invalidColor = new Color(1f, 0f, 0f, 0.5f);

    public bool IsPlacing { get; private set; }
    public bool IsMoving { get; private set; } // ★ 移動モード中かどうか（掴んでいる施設があるか）
    private Facility _movingFacility; // ★ 移動モードで掴んでいる施設

    private FacilityType _selectedType;
    private UnitDomain _selectedDomain = UnitDomain.Ground;
    private TargetDomain _selectedTargetDomain = TargetDomain.Ground;
    private float _selectedMaxHp = 100f;
    private float _selectedRange = 5f;
    private float _selectedDamage = 10f;
    private float _selectedInterval = 1f;
    private float _selectedAoeRadius = 0f;
    private Vector2Int _selectedGridSize = Vector2Int.one;
    private string _selectedCompanyId;
    private bool _selectedIsHeadquarters;

    private double _selectedCashCost;
    private Dictionary<ResourceType, float> _selectedResourceCosts;

    private SpriteRenderer _ghostRenderer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (targetCamera == null) targetCamera = Camera.main;
        if (placementGhost != null)
        {
            _ghostRenderer = placementGhost.GetComponentInChildren<SpriteRenderer>();
            placementGhost.SetActive(false);
        }
    }

    // 建設UIのボタンから呼んで配置モードに入る
    public void EnterPlacementMode(
        FacilityType type,
        double cashCost,
        Dictionary<ResourceType, float> resourceCosts,
        UnitDomain domain = UnitDomain.Ground,
        TargetDomain targetDomain = TargetDomain.Ground,
        float maxHp = 100f,
        float range = 5f,
        float attackDamage = 10f,
        float attackInterval = 1f,
        float aoeRadius = 0f,
        Vector2Int? gridSize = null)
    {
        IsMoving = false;
        _movingFacility = null;

        _selectedType = type;
        _selectedCashCost = cashCost;
        _selectedResourceCosts = resourceCosts;
        _selectedDomain = domain;
        _selectedTargetDomain = targetDomain;
        _selectedMaxHp = maxHp;
        _selectedRange = range;
        _selectedDamage = attackDamage;
        _selectedInterval = attackInterval;
        _selectedAoeRadius = aoeRadius;
        _selectedGridSize = gridSize ?? Vector2Int.one;

        IsPlacing = true;
        if (placementGhost != null)
        {
            // ゴーストのスケールをサイズに合わせる（1×1スプライト前提）
            placementGhost.transform.localScale = new Vector3(_selectedGridSize.x, _selectedGridSize.y, 1f);
            placementGhost.SetActive(true);
        }
    }

    public void EnterPlacementMode(FacilityData data, string companyId = null, bool isHeadquarters = false)
    {
        if (data == null) return;

        _selectedCompanyId = companyId;
        _selectedIsHeadquarters = isHeadquarters;

        EnterPlacementMode(
            data.facilityType,
            data.cashCost,
            data.BuildResourceCostDictionary(),
            data.domain,
            data.attackTargetDomain,
            data.maxHp,
            data.range,
            data.attackDamage,
            data.attackInterval,
            data.aoeRadius,
            data.gridSize
        );
    }

    public void EnterPlacementMode(FacilityData data)
    {
        if (data == null) return;

        EnterPlacementMode(
            data.facilityType,
            data.cashCost,
            data.BuildResourceCostDictionary(),
            data.domain,
            data.attackTargetDomain,
            data.maxHp,
            data.range,
            data.attackDamage,
            data.attackInterval,
            data.aoeRadius,
            data.gridSize
        );
    }

    // ★ 移動モード開始（FacilitySelectionController から呼ぶ）
    public void EnterMoveMode(Facility facility)
    {
        if (facility == null || !facility.IsAlive) return;

        _movingFacility = facility;
        // もし Facility に GridSize / Size があればそれを使用（なければ Vector2Int.one）
        _selectedGridSize = facility.GridSize;

        IsPlacing = true;
        IsMoving = true;

        if (placementGhost != null)
        {
            placementGhost.transform.localScale = new Vector3(_selectedGridSize.x, _selectedGridSize.y, 1f);
            placementGhost.SetActive(true);
        }
    }

    public void CancelPlacementMode()
    {
        IsPlacing = false;
        IsMoving = false;
        _movingFacility = null;
        if (placementGhost != null) placementGhost.SetActive(false);
    }

    private void Update()
    {
        if (!IsPlacing) return;

        // オーバーレイ表示中は配置不可
        if (GameManager.Instance != null && !GameManager.Instance.IsMainUiInteractable)
        {
            CancelPlacementMode();
            return;
        }

        // Escapeキーでキャンセル
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            CancelPlacementMode();
            return;
        }

        var mouse = Mouse.current;
        if (mouse == null || MapGridManager.Instance == null || targetCamera == null) return;

        // 右クリックでキャンセル
        if (mouse.rightButton.wasPressedThisFrame)
        {
            CancelPlacementMode();
            return;
        }

        Vector2 screenPos = mouse.position.ReadValue();
        Vector3 worldPos = targetCamera.ScreenToWorldPoint(screenPos);
        Vector2Int originCell = MapGridManager.Instance.WorldToCell(worldPos);
        Vector2 snapWorldPos = MapGridManager.Instance.CellAreaToWorldCenter(originCell, _selectedGridSize);

        bool canPlace = MapGridManager.Instance.CanPlaceAt(originCell, _selectedGridSize);

        // ゴースト位置・色の更新
        if (placementGhost != null)
        {
            placementGhost.transform.position = new Vector3(snapWorldPos.x, snapWorldPos.y, 0f);
            if (_ghostRenderer != null)
            {
                _ghostRenderer.color = canPlace ? validColor : invalidColor;
            }
        }

        // UI上のクリックであればマップ配置しない
        bool isOverUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        // 左クリックで配置 or 移動実行
        if (mouse.leftButton.wasPressedThisFrame && !isOverUi && canPlace)
        {
            if (IsMoving)
            {
                TryMoveTo(originCell, snapWorldPos);
            }
            else
            {
                TryPlaceAt(snapWorldPos);
            }
        }
    }

    private void TryPlaceAt(Vector2 worldPos)
    {
        if (GameManager.Instance == null || EconomyManager.Instance == null) return;

        int id = GameManager.Instance.State.IssueNextId();
        var facility = new Facility(
            id,
            _selectedType,
            _selectedMaxHp,
            worldPos,
            _selectedDomain,
            _selectedTargetDomain,
            _selectedRange,
            _selectedDamage,
            _selectedInterval,
            _selectedAoeRadius,
            _selectedGridSize
        );

        bool constructed = EconomyManager.Instance.TryConstructFacility(
            facility,
            _selectedCashCost,
            _selectedResourceCosts
        );

        if (constructed)
        {
            if (!string.IsNullOrEmpty(_selectedCompanyId) && CompanyManager.Instance != null)
            {
                if (_selectedIsHeadquarters)
                {
                    CompanyManager.Instance.RegisterHeadquarters(_selectedCompanyId, id);
                }
                else
                {
                    CompanyManager.Instance.LinkFacilityToCompany(id, _selectedCompanyId);
                }
            }
        }
        else
        {
            Debug.LogWarning("資金または資源が不足しているため配置できません。");
        }
    }

    private void TryMoveTo(Vector2Int newOriginCell, Vector2 snapWorldPos)
    {
        if (_movingFacility == null || !_movingFacility.IsAlive || MapGridManager.Instance == null)
        {
            CancelPlacementMode();
            return;
        }

        // 1. 古い占有セルを解放
        MapGridManager.Instance.ReleaseByFacilityId(_movingFacility.Id);

        // 2. 新しいセルを占有登録
        if (!MapGridManager.Instance.TryOccupyCells(newOriginCell, _selectedGridSize, _movingFacility.Id))
        {
            // 万が一失敗したら元のセルに戻す
            Vector2Int oldCell = MapGridManager.Instance.WorldToCell(_movingFacility.Position);
            MapGridManager.Instance.TryOccupyCells(oldCell, _selectedGridSize, _movingFacility.Id);
            return;
        }

        // 3. 座標を更新
        _movingFacility.Position = new Vector2(snapWorldPos.x, snapWorldPos.y);

        Debug.Log($"施設を移動しました: {_movingFacility.Id} -> {newOriginCell}");

        // 移動完了したらゴーストを消して終了（連続して別の建物を移動したい場合は _movingFacility = null; だけ残す）
        CancelPlacementMode();
    }
}