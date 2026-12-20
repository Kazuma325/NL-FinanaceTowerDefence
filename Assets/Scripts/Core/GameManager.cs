using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public GameState State { get; private set; } = new GameState();
    public SaveLoadManager SaveLoad { get; private set; } = new SaveLoadManager();

    public int CurrentSlotIndex { get; private set; } = -1;
    public OverlayState CurrentOverlay { get; private set; } = OverlayState.None;

    // 背後UIの操作可否判定用（Result/Settlement/Repair/GameOver表示中はfalse）
    public bool IsMainUiInteractable => CurrentOverlay == OverlayState.None;

    // 手動セーブ可否（Strategyかつオーバーレイなしのみ許可）
    public bool CanManualSave =>
        CurrentSlotIndex >= 0 &&
        State.currentPhase == GamePhase.Strategy &&
        CurrentOverlay == OverlayState.None;

    // 各システム・UIが購読するイベント
    public event Action<GamePhase> OnPhaseChanged;
    public event Action<OverlayState> OnOverlayChanged;
    public event Action OnGameStateLoaded;

    private bool _isBaseDestroyedInLastBattle = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    // --- ゲーム開始・ロード・セーブ ---

    public bool StartNewGame(int slotIndex)
    {
        if (SaveLoad.HasSaveData(slotIndex))
        {
            Debug.LogWarning($"スロット {slotIndex} は既に使用中です。");
            return false;
        }

        CurrentSlotIndex = slotIndex;
        State = new GameState();
        SetOverlay(OverlayState.None);
        SaveLoad.Save(slotIndex, State); // 初期自動保存
        OnGameStateLoaded?.Invoke();
        OnPhaseChanged?.Invoke(State.currentPhase);
        return true;
    }

    public bool LoadGame(int slotIndex)
    {
        GameState loaded = SaveLoad.Load(slotIndex);
        if (loaded == null) return false;

        CurrentSlotIndex = slotIndex;
        State = loaded;
        SetOverlay(OverlayState.None);
        OnGameStateLoaded?.Invoke();
        OnPhaseChanged?.Invoke(State.currentPhase);
        return true;
    }

    public bool ManualSave()
    {
        if (!CanManualSave)
        {
            Debug.LogWarning("現在は手動セーブできません（Strategy Phaseのみ可）。");
            return false;
        }
        return SaveLoad.Save(CurrentSlotIndex, State);
    }

    // --- フェーズ・オーバーレイ遷移 ---

    public void StartBattle()
    {
        if (State.currentPhase != GamePhase.Strategy || CurrentOverlay != OverlayState.None)
            return;

        _isBaseDestroyedInLastBattle = false;
        SetPhase(GamePhase.Battle);
    }

    // Battle終了時に呼ぶ（基地破壊フラグを受け取る）
    public void EndBattle(bool isBaseDestroyed)
    {
        if (State.currentPhase != GamePhase.Battle) return;

        _isBaseDestroyedInLastBattle = isBaseDestroyed;
        if (isBaseDestroyed)
        {
            State.baseHp = 0f;
        }

        // 確定仕様：内部フェーズをStrategyに戻してからResultを表示
        SetPhase(GamePhase.Strategy);
        SetOverlay(OverlayState.Result);
    }

    public void CloseResult()
    {
        if (CurrentOverlay != OverlayState.Result) return;

        // Resultの次は必ずSettlement
        SetOverlay(OverlayState.Settlement);
        // TODO: ここでSettlementSystemの精算処理を呼び出す（1 Battleにつき1回）
    }

    public void CloseSettlement(bool isGameOver)
    {
        if (CurrentOverlay != OverlayState.Settlement) return;

        if (isGameOver)
        {
            SetOverlay(OverlayState.GameOver);
            return;
        }

        if (_isBaseDestroyedInLastBattle)
        {
            SetOverlay(OverlayState.Repair);
        }
        else
        {
            AdvanceWaveIfNeeded();
            SetOverlay(OverlayState.None);
        }
    }

    // Repair画面で基地修理が完了した時
    public void FinishRepair(bool repairedSuccessfully)
    {
        if (CurrentOverlay != OverlayState.Repair) return;

        if (!repairedSuccessfully)
        {
            SetOverlay(OverlayState.GameOver);
            return;
        }

        State.baseHp = State.baseMaxHp;

        // 通常ウェーブで基地破壊された場合は次ウェーブへ、最終ウェーブは再挑戦（クリア扱いにしない）
        bool isFinalWave = !State.isEndlessMode && State.currentWave == State.maxNormalWaves;
        if (!isFinalWave)
        {
            State.currentWave++;
        }

        _isBaseDestroyedInLastBattle = false;
        SetOverlay(OverlayState.None);
    }

    private void AdvanceWaveIfNeeded()
    {
        if (State.isEndlessMode || State.currentWave < State.maxNormalWaves)
        {
            State.currentWave++;
        }
    }

    private void SetPhase(GamePhase nextPhase)
    {
        if (State.currentPhase == nextPhase) return;
        State.currentPhase = nextPhase;
        OnPhaseChanged?.Invoke(nextPhase);

        Debug.Log($"Game Phase changed to {nextPhase}");
    }

    private void SetOverlay(OverlayState nextOverlay)
    {
        if (CurrentOverlay == nextOverlay) return;
        CurrentOverlay = nextOverlay;
        OnOverlayChanged?.Invoke(nextOverlay);
        Debug.Log($"Overlay State changed to {nextOverlay}");
    }
}