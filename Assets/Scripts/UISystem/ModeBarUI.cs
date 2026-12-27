using System;
using UnityEngine;
using UnityEngine.UI;

public enum UIMode
{
    Default = 0,
    Build = 1,
    Move = 2,
    Demolish = 3,
    Portfolio = 4,
    Market = 5
}

public class ModeBarUI : MonoBehaviour
{
    public static ModeBarUI Instance { get; private set; }

    [Header("Mode Buttons")]
    [SerializeField] private Button defaultButton;
    [SerializeField] private Button buildButton;
    [SerializeField] private Button moveButton;
    [SerializeField] private Button demolishButton;
    [SerializeField] private Button portfolioButton;
    [SerializeField] private Button marketButton;

    [Header("Window / Panel References")]
    [SerializeField] private GameObject buildMenuPanel;        // 建設ボタン一覧の親パネル
    [SerializeField] private MarketWindowUI marketWindow;
    [SerializeField] private PortfolioWindowUI portfolioWindow;

    [Header("Visual Feedback (選択時に少し上に移動)")]
    [SerializeField] private float selectedOffsetY = 20f;

    public UIMode CurrentMode { get; private set; } = UIMode.Default;
    public event Action<UIMode> OnModeChanged;

    // 各ボタンの初期 Y 座標を保存
    private Vector2 _defaultBasePos, _buildBasePos, _moveBasePos, _demolishBasePos, _portfolioBasePos, _marketBasePos;

    private bool _isChangingMode = false; // モード変更中に再度ボタンを押すと無限ループになるのを防ぐフラグ

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        SaveBasePositions();
        BindButtons();
    }

    private void Start()
    {
        // ゲーム開始時は Default モード（他ウィンドウは閉じる）
        SetMode(UIMode.Default);

        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged += HandlePhaseChanged;
            HandlePhaseChanged(GameManager.Instance.State.currentPhase);
        }
    }

    private void OnDestroy()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
        }
    }

    private void SaveBasePositions()
    {
        _defaultBasePos = GetAnchoredPos(defaultButton);
        _buildBasePos = GetAnchoredPos(buildButton);
        _moveBasePos = GetAnchoredPos(moveButton);
        _demolishBasePos = GetAnchoredPos(demolishButton);
        _portfolioBasePos = GetAnchoredPos(portfolioButton);
        _marketBasePos = GetAnchoredPos(marketButton);
    }

    private Vector2 GetAnchoredPos(Button btn)
    {
        if (btn == null) return Vector2.zero;
        var rect = btn.GetComponent<RectTransform>();
        return rect != null ? rect.anchoredPosition : Vector2.zero;
    }

    private void SetAnchoredPos(Button btn, Vector2 pos)
    {
        if (btn == null) return;
        var rect = btn.GetComponent<RectTransform>();
        if (rect != null) rect.anchoredPosition = pos;
    }

    private void BindButtons()
    {
        if (defaultButton != null) defaultButton.onClick.AddListener(() => SetMode(UIMode.Default));
        if (buildButton != null) buildButton.onClick.AddListener(() => ToggleMode(UIMode.Build));
        if (moveButton != null) moveButton.onClick.AddListener(() => ToggleMode(UIMode.Move));
        if (demolishButton != null) demolishButton.onClick.AddListener(() => ToggleMode(UIMode.Demolish));
        if (portfolioButton != null) portfolioButton.onClick.AddListener(() => ToggleMode(UIMode.Portfolio));
        if (marketButton != null) marketButton.onClick.AddListener(() => ToggleMode(UIMode.Market));
    }

    // 同じボタンをもう一度押したら Default に戻す
    public void ToggleMode(UIMode mode)
    {
        if (CurrentMode == mode)
        {
            SetMode(UIMode.Default);
        }
        else
        {
            SetMode(mode);
        }
    }

    public void SetMode(UIMode newMode)
    {
        if (_isChangingMode) return;
        _isChangingMode = true;

        try
        {
            CurrentMode = newMode;

            // 1. これから開くもの「以外」を閉じる
            if (buildMenuPanel != null)
                buildMenuPanel.SetActive(newMode == UIMode.Build);

            if (marketWindow != null)
            {
                if (newMode == UIMode.Market) marketWindow.OpenWindow();
                else marketWindow.CloseWindow();
            }

            if (portfolioWindow != null)
            {
                if (newMode == UIMode.Portfolio) portfolioWindow.OpenWindow();
                else portfolioWindow.CloseWindow();
            }

            if (FacilityPlacementController.Instance != null)
                FacilityPlacementController.Instance.CancelPlacementMode();

            // 2. ボタンの Y 座標を更新
            UpdateButtonPositions();

            OnModeChanged?.Invoke(CurrentMode);
        }
        finally
        {
            _isChangingMode = false;
        }
    }

    private void UpdateButtonPositions()
    {
        Vector2 up = new Vector2(0f, selectedOffsetY);

        SetAnchoredPos(defaultButton, CurrentMode == UIMode.Default ? _defaultBasePos + up : _defaultBasePos);
        SetAnchoredPos(buildButton, CurrentMode == UIMode.Build ? _buildBasePos + up : _buildBasePos);
        SetAnchoredPos(moveButton, CurrentMode == UIMode.Move ? _moveBasePos + up : _moveBasePos);
        SetAnchoredPos(demolishButton, CurrentMode == UIMode.Demolish ? _demolishBasePos + up : _demolishBasePos);
        SetAnchoredPos(portfolioButton, CurrentMode == UIMode.Portfolio ? _portfolioBasePos + up : _portfolioBasePos);
        SetAnchoredPos(marketButton, CurrentMode == UIMode.Market ? _marketBasePos + up : _marketBasePos);
    }

    // Battle 中は Default / Portfolio / Market のみ表示
    private void HandlePhaseChanged(GamePhase phase)
    {
        bool isStrategy = (phase == GamePhase.Strategy);

        if (buildButton != null) buildButton.gameObject.SetActive(isStrategy);
        if (moveButton != null) moveButton.gameObject.SetActive(isStrategy);
        if (demolishButton != null) demolishButton.gameObject.SetActive(isStrategy);

        // Battle に入った瞬間に建設・移動・解体中だったら Default に戻す
        if (!isStrategy && (CurrentMode == UIMode.Build || CurrentMode == UIMode.Move || CurrentMode == UIMode.Demolish))
        {
            SetMode(UIMode.Default);
        }
    }
}