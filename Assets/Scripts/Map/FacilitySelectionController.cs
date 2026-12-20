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

    private void Update()
    {
        // オーバーレイ表示中は選択不可
        if (GameManager.Instance != null && !GameManager.Instance.IsMainUiInteractable)
            return;

        // 建設・配置モード中は選択を反応させない
        if (FacilityPlacementController.Instance != null && FacilityPlacementController.Instance.IsPlacing)
            return;

        var mouse = Mouse.current;
        if (mouse == null || MapGridManager.Instance == null || targetCamera == null) return;

        // Escape または右クリックで選択解除
        if ((Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ||
            mouse.rightButton.wasPressedThisFrame)
        {
            ClearSelection();
            return;
        }

        if (!mouse.leftButton.wasPressedThisFrame) return;

        // UI上のクリックなら無視
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        Vector2 screenPos = mouse.position.ReadValue();
        Vector3 worldPos = targetCamera.ScreenToWorldPoint(screenPos);
        Vector2Int cell = MapGridManager.Instance.WorldToCell(worldPos);

        if (MapGridManager.Instance.TryGetFacilityIdAt(cell, out int facilityId))
        {
            Facility target = BattleManager.Instance != null
                ? BattleManager.Instance.Facilities.FirstOrDefault(f => f.Id == facilityId && f.IsAlive)
                : null;

            if (target != null)
            {
                SelectFacility(target);
                return;
            }
        }

        ClearSelection();
    }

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