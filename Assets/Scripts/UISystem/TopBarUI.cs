using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TopBarUI : MonoBehaviour
{
    [Header("HUD Texts")]
    [SerializeField] private TMP_Text waveText;
    [SerializeField] private TMP_Text phaseText;
    [SerializeField] private TMP_Text cashText;
    [SerializeField] private TMP_Text baseHpText;
    [SerializeField] private TMP_Text resourcesText;
    [Header("Refresh Interval")]
    [SerializeField] private float refreshInterval = 0.25f;

    private float _timer = 0f;

    private void Update()
    {
        _timer += Time.deltaTime;
        if (_timer >= refreshInterval)
        {
            _timer = 0f;
            Refresh();
        }
    }

    public void Refresh()
    {
        if (GameManager.Instance == null) return;
        GameState state = GameManager.Instance.State;

        if (waveText != null) waveText.text = $"Wave {state.currentWave}";
        if (phaseText != null) phaseText.text = state.currentPhase.ToString();
        if (cashText != null) cashText.text = $"Cash: {state.cash:N0}";
        if (baseHpText != null) baseHpText.text = $"Base HP: {state.baseHp:F0}/{state.baseMaxHp:F0}";

        if (resourcesText != null && EconomyManager.Instance != null)
        {
            float wood = EconomyManager.Instance.GetResourceState(ResourceType.Wood).amount;
            float stone = EconomyManager.Instance.GetResourceState(ResourceType.Stone).amount;
            float metal = EconomyManager.Instance.GetResourceState(ResourceType.Metal).amount;
            float oil = EconomyManager.Instance.GetResourceState(ResourceType.Oil).amount;
            resourcesText.text = $"W:{wood:F0} S:{stone:F0} M:{metal:F0} O:{oil:F0}";
        }
    }
}