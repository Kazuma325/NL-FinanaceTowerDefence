using System;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class FacilitySelectionController : MonoBehaviour
{
    public static FacilitySelectionController Instance { get; private set; }

    [Header("References")]
    [SerializeField] private Camera targetCamera;

    public Facility SelectedFacility { get; private set; }
    public Facility MovingFacility { get; private set; } // ★ 移動モードで掴んでいる施設

    // 施設コンテキストメニュー等のUIが購読するイベント
    public event Action<Facility> OnFacilitySelected;
    public event Action OnSelectionCleared;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        if (targetCamera == null) targetCamera = Camera.main;
    }

    private void Start()
    {
        if (ModeBarUI.Instance != null)
        {
            ModeBarUI.Instance.OnModeChanged += HandleModeChanged;
        }
    }

    private void OnDestroy()
    {
        if (ModeBarUI.Instance != null)
        {
            ModeBarUI.Instance.OnModeChanged -= HandleModeChanged;
        }
    }

    private void HandleModeChanged(UIMode newMode)
    {
        // モードが切り替わったら選択や移動中の掴みを解除
        ClearSelection();
        MovingFacility = null;
    }

    private void Update()
    {
        // オーバーレイ表示中は選択不可
        if (GameManager.Instance != null && !GameManager.Instance.IsMainUiInteractable)
            return;

        // 建設・配置モード中は選択を反応させない
        if (FacilityPlacementController.Instance != null && FacilityPlacementController.Instance.IsPlacing)
            return;

        // ModeBarUI が無い場合は Default 扱い
        UIMode mode = ModeBarUI.Instance != null ? ModeBarUI.Instance.CurrentMode : UIMode.Default;

        // Default / Move / Demolish 以外のモード（ウィンドウ表示中など）では反応させない
        if (mode != UIMode.Default && mode != UIMode.Move && mode != UIMode.Demolish)
            return;

        var mouse = Mouse.current;
        if (mouse == null || MapGridManager.Instance == null || targetCamera == null) return;

        // Escape または右クリックで選択・移動解除
        if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            mouse.rightButton.wasPressedThisFrame)
        {
            ClearSelection();
            MovingFacility = null;
            return;
        }

        if (!mouse.leftButton.wasPressedThisFrame) return;

        // UI上のクリックなら無視
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Vector2 screenPos = mouse.position.ReadValue();
        Vector3 worldPos = targetCamera.ScreenToWorldPoint(screenPos);
        Vector2Int cell = MapGridManager.Instance.WorldToCell(worldPos);

        // ★ モード別にクリック処理を分岐
        switch (mode)
        {
            case UIMode.Default:
                HandleDefaultClick(cell);
                break;
            case UIMode.Demolish:
                HandleDemolishClick(cell);
                break;
            case UIMode.Move:
                HandleMoveClick(cell);
                break;
        }
    }

    // --- 各モードのクリック処理 ---

    private void HandleDefaultClick(Vector2Int cell)
    {
        Facility target = GetAliveFacilityAt(cell);
        if (target != null)
        {
            SelectFacility(target);
        }
        else
        {
            ClearSelection();
        }
    }

    private void HandleDemolishClick(Vector2Int cell)
    {
        Facility target = GetAliveFacilityAt(cell);
        if (target == null) return;
        if(target.Type == FacilityType.Base)
        {
            // 基地は破壊できない
            Debug.Log("基地は破壊できません。");
            return;
        }

        // EconomyManager.RemoveFacility が基地保護やマップ解放を行う前提
        if (EconomyManager.Instance != null)
        {
            EconomyManager.Instance.RemoveFacility(target);
            ClearSelection();
        }
    }

    private void HandleMoveClick(Vector2Int cell)
    {
        Facility target = GetAliveFacilityAt(cell);
        if (target != null && target.IsAlive && FacilityPlacementController.Instance != null)
        {
            FacilityPlacementController.Instance.EnterMoveMode(target);
        }
    }

    private Facility GetAliveFacilityAt(Vector2Int cell)
    {
        if (MapGridManager.Instance == null || BattleManager.Instance == null) return null;

        if (MapGridManager.Instance.TryGetFacilityIdAt(cell, out int facilityId))
        {
            return BattleManager.Instance.Facilities.FirstOrDefault(f => f.Id == facilityId && f.IsAlive);
        }
        return null;
    }

    // --- 既存の選択API ---

    public void SelectFacility(Facility facility)
    {
        if (facility == null)
        {
            ClearSelection();
            return;
        }
        SelectedFacility = facility;
        OnFacilitySelected?.Invoke(facility);
    }

    public void ClearSelection()
    {
        if (SelectedFacility == null) return;
        SelectedFacility = null;
        OnSelectionCleared?.Invoke();
    }
}