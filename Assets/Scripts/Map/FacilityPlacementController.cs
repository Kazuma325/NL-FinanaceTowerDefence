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

    private FacilityType _selectedType;
    private UnitDomain _selectedDomain = UnitDomain.Ground;
    private TargetDomain _selectedTargetDomain = TargetDomain.Ground;
    private float _selectedMaxHp = 100f;
    private float _selectedRange = 5f;
    private float _selectedDamage = 10f;
    private float _selectedInterval = 1f;
    private float _selectedAoeRadius = 0f;
    private Vector2Int _selectedGridSize = Vector2Int.one;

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

    public void CancelPlacementMode()
    {
        IsPlacing = false;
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

        // 左クリックで配置実行
        if (mouse.leftButton.wasPressedThisFrame && !isOverUi && canPlace)
        {
            TryPlaceAt(snapWorldPos);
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
            // 連続配置したくない場合はここで CancelPlacementMode(); を呼ぶ
            Debug.Log($"施設を配置しました: {_selectedType} (ID:{id}) at {worldPos}");
        }
        else
        {
            Debug.LogWarning("資金または資源が不足しているため配置できません。");
        }
    }
}