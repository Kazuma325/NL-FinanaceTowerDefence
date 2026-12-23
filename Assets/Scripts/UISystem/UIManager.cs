using UnityEngine;

public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("Main UI (背後UI)")]
    [SerializeField] private CanvasGroup mainUiCanvasGroup;
    [SerializeField] private GameObject strategyControlsPanel;
    [SerializeField] private GameObject battleControlsPanel;

    [Header("Overlays")]
    [SerializeField] private GameObject resultOverlay;
    [SerializeField] private GameObject settlementOverlay;
    [SerializeField] private GameObject repairOverlay;
    [SerializeField] private GameObject gameOverOverlay;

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
            GameManager.Instance.OnOverlayChanged += HandleOverlayChanged;
        }
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnPhaseChanged -= HandlePhaseChanged;
            GameManager.Instance.OnOverlayChanged -= HandleOverlayChanged;
        }
        _isSubscribed = false;
    }

    private void HandlePhaseChanged(GamePhase phase)
    {
        if (strategyControlsPanel != null)
            strategyControlsPanel.SetActive(phase == GamePhase.Strategy);
        if (battleControlsPanel != null)
            battleControlsPanel.SetActive(phase == GamePhase.Battle);
    }

    private void HandleOverlayChanged(OverlayState overlay)
    {
        // 確定仕様：オーバーレイ表示中は背後にある通常UIへの操作を禁止
        bool isMainInteractable = overlay == OverlayState.None;
        if (mainUiCanvasGroup != null)
        {
            mainUiCanvasGroup.interactable = isMainInteractable;
            mainUiCanvasGroup.blocksRaycasts = isMainInteractable;
        }

        if (resultOverlay != null) resultOverlay.SetActive(overlay == OverlayState.Result);
        if (settlementOverlay != null) settlementOverlay.SetActive(overlay == OverlayState.Settlement);
        if (repairOverlay != null) repairOverlay.SetActive(overlay == OverlayState.Repair);
        if (gameOverOverlay != null) gameOverOverlay.SetActive(overlay == OverlayState.GameOver);
    }

    // --- 各画面ボタン用の呼び出し窓口 ---

    public void OnClickStartBattle()
    {
        GameManager.Instance?.StartBattle();
    }

    public void OnClickManualSave()
    {
        GameManager.Instance?.ManualSave();
    }

    public void OnClickCloseResult()
    {
        GameManager.Instance?.CloseResult();
    }

    public void OnClickCloseSettlement()
    {
        SettlementManager.Instance?.ConfirmAndCloseSettlement();
    }

    public void OnClickFinishRepair(bool repairedSuccessfully)
    {
        GameManager.Instance?.FinishRepair(repairedSuccessfully);
    }
}