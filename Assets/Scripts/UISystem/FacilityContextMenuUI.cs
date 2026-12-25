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

    // 取引ウィンドウ側が購読して該当銘柄を開くためのイベント
    public event Action<int> OnRequestOpenStock;

    private Facility _currentFacility;

    private bool _isSubscribed = false;

    private void Awake()
    {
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
        }
    }

    public void Show(Facility facility)
    {
        _currentFacility = facility;
        if (menuPanel != null) menuPanel.SetActive(true);
        RefreshTexts();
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