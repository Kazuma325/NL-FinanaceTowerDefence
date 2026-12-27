using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class FacilityContextMenuUI : MonoBehaviour
{
    [Header("Root Panel")]
    [SerializeField] private GameObject menuPanel;

    [Header("Texts (TextMeshPro)")]
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text hpText;
    [SerializeField] private TMP_Text statusText;

    [Header("Buttons")]
    [SerializeField] private Button repairButton;
    [SerializeField] private Button removeButton;
    [SerializeField] private Button openStockButton;
    [SerializeField] private Button closeButton;

    [Header("Settings (暫定)")]
    [SerializeField] private double repairCostPerHp = 1.0;

    [Header("Positioning (Screen Space - Overlay)")]
    [SerializeField] private Vector3 worldOffset = new Vector3(0f, 1.5f, 0f); // 建物の少し上に出すためのオフセット
    [SerializeField] private Vector2 screenPadding = new Vector2(16f, 16f);   // 画面端からの余白（ピクセル）

    private RectTransform _menuRect;
    private Camera _mainCamera;

    // 取引ウィンドウ側が購読して該当銘柄を開くためのイベント
    public event Action<int> OnRequestOpenStock;

    private Facility _currentFacility;

    private bool _isSubscribed = false;

    private void Awake()
    {
        if (menuPanel != null) _menuRect = menuPanel.GetComponent<RectTransform>();

        _mainCamera = Camera.main;
        if (repairButton != null) repairButton.onClick.AddListener(OnClickRepair);
        if (removeButton != null) removeButton.onClick.AddListener(OnClickRemove);
        if (openStockButton != null) openStockButton.onClick.AddListener(OnClickOpenStock);
        if (closeButton != null) closeButton.onClick.AddListener(Hide);

        Hide();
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
        if (FacilitySelectionController.Instance != null)
        {
            FacilitySelectionController.Instance.OnFacilitySelected += Show;
            FacilitySelectionController.Instance.OnSelectionCleared += Hide;
            _isSubscribed = true;
        }
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        if (FacilitySelectionController.Instance != null)
        {
            FacilitySelectionController.Instance.OnFacilitySelected -= Show;
            FacilitySelectionController.Instance.OnSelectionCleared -= Hide;
            _isSubscribed = false;
        }
    }

    private void Update()
    {
        if (menuPanel != null && menuPanel.activeSelf && _currentFacility != null)
        {
            if (!_currentFacility.IsAlive)
            {
                Hide();
                return;
            }
            RefreshTexts();
            UpdateMenuPosition();
        }
    }

    public void Show(Facility facility)
    {
        _currentFacility = facility;
        if (menuPanel != null) menuPanel.SetActive(true);
        RefreshTexts();
        UpdateMenuPosition();
    }

    public void Hide()
    {
        _currentFacility = null;
        if (menuPanel != null) menuPanel.SetActive(false);
    }

    private void RefreshTexts()
    {
        if (_currentFacility == null) return;

        if (titleText != null)
            titleText.text = $"{_currentFacility.Type} (ID: {_currentFacility.Id})";

        if (hpText != null)
            hpText.text = $"HP: {_currentFacility.Hp:F0} / {_currentFacility.MaxHp:F0}";

        bool needsRepair = _currentFacility.Hp < _currentFacility.MaxHp;
        if (repairButton != null) repairButton.interactable = needsRepair;

        if (removeButton != null)
            removeButton.interactable = _currentFacility.Type != FacilityType.Base; // 基地は撤去不可

        if (openStockButton != null && StockMarketManager.Instance != null)
        {
            Stock stock = StockMarketManager.Instance.GetStockByFacilityId(_currentFacility.Id);
            openStockButton.interactable = stock != null;
        }
    }

    private void UpdateMenuPosition()
    {
        if (_currentFacility == null || _menuRect == null) return;
        if (_mainCamera == null) _mainCamera = Camera.main;
        if (_mainCamera == null) return;

        // 施設のワールド座標 + 上方向オフセットをスクリーン座標へ変換
        Vector3 worldPos = new Vector3(_currentFacility.Position.x, _currentFacility.Position.y, 0f) + worldOffset;
        Vector3 screenPos = _mainCamera.WorldToScreenPoint(worldPos);

        // カメラの後ろにある場合は非表示（または画面外にしないための保険）
        if (screenPos.z < 0f) return;

        // 画面端からはみ出さないようにクランプ
        Vector2 size = _menuRect.rect.size;
        Vector2 pivot = _menuRect.pivot;
        float scale = _menuRect.lossyScale.x; // CanvasScaler による拡大縮小を考慮

        float minX = screenPadding.x + size.x * pivot.x * scale;
        float maxX = Screen.width - screenPadding.x - size.x * (1f - pivot.x) * scale;
        float minY = screenPadding.y + size.y * pivot.y * scale;
        float maxY = Screen.height - screenPadding.y - size.y * (1f - pivot.y) * scale;

        screenPos.x = Mathf.Clamp(screenPos.x, minX, Mathf.Max(minX, maxX));
        screenPos.y = Mathf.Clamp(screenPos.y, minY, Mathf.Max(minY, maxY));

        _menuRect.position = screenPos;
    }

    private void OnClickRepair()
    {
        if (_currentFacility == null || EconomyManager.Instance == null) return;

        float missingHp = _currentFacility.MaxHp - _currentFacility.Hp;
        if (missingHp <= 0f) return;

        bool ok = EconomyManager.Instance.TryRepairFacility(_currentFacility, missingHp, repairCostPerHp);
        if (statusText != null)
        {
            statusText.text = ok ? "修理しました。" : "現金が不足しています。";
        }
        RefreshTexts();
    }

    private void OnClickRemove()
    {
        if (_currentFacility == null || EconomyManager.Instance == null) return;
        if (_currentFacility.Type == FacilityType.Base) return;

        EconomyManager.Instance.RemoveFacility(_currentFacility);
        FacilitySelectionController.Instance?.ClearSelection();
        Hide();
    }

    private void OnClickOpenStock()
    {
        if (_currentFacility == null || StockMarketManager.Instance == null) return;

        Stock stock = StockMarketManager.Instance.GetStockByFacilityId(_currentFacility.Id);
        if (stock != null)
        {
            OnRequestOpenStock?.Invoke(stock.Id);
        }
    }
}