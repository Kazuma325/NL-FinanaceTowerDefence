using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SettlementOverlayUI : MonoBehaviour
{
    [Header("Report Texts")]
    [SerializeField] private TMP_Text incomeSummaryText;
    [SerializeField] private TMP_Text expenseSummaryText;
    [SerializeField] private TMP_Text resourceGainedText;
    [SerializeField] private TMP_Text netAndUnrealizedText;

    [Header("Shortfall Liquidation")]
    [SerializeField] private GameObject liquidationPanel;
    [SerializeField] private TMP_Text shortfallText;
    [SerializeField] private Button confirmCloseButton;

    private bool _isSubscribed = false;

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
        if (SettlementManager.Instance != null)
        {
            SettlementManager.Instance.OnSettlementCompleted += DisplayReport;
            if (SettlementManager.Instance.LastReport != null)
            {
                DisplayReport(SettlementManager.Instance.LastReport);
            }
        }
        _isSubscribed = true;
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        if (SettlementManager.Instance != null)
        {
            SettlementManager.Instance.OnSettlementCompleted -= DisplayReport;
        }
        _isSubscribed = false;
    }

    public void DisplayReport(SettlementReport report)
    {
        if (report == null) return;

        if (incomeSummaryText != null)
        {
            incomeSummaryText.text =
                $"[収入]\n" +
                $"債券利息: {report.BondCouponIncome:N0}\n" +
                $"債券償還: {report.BondRedemptionIncome:N0}\n" +
                $"保険金: {report.InsuranceIncome:N0}\n" +
                $"オプション: {report.OptionIncome:N0}\n" +
                $"撃破収益: {report.EnemyKillCashIncome:N0}";
        }

        if (expenseSummaryText != null)
        {
            expenseSummaryText.text =
                $"[支出]\n" +
                $"ローン元本: {report.LoanPrincipalRepayment:N0}\n" +
                $"ローン利息: {report.LoanInterestRepayment:N0}\n" +
                $"オプション支払: {report.OptionExpense:N0}";
        }

        if (resourceGainedText != null)
        {
            string res = "[資源獲得]\n";
            foreach (var kv in report.GainedResources)
            {
                res += $"{kv.Key}: +{kv.Value:F1}  ";
            }
            resourceGainedText.text = res;
        }

        if (netAndUnrealizedText != null)
        {
            netAndUnrealizedText.text =
                $"純収支（実現）: {report.NetCashFlow:N0}\n" +
                $"含み損益: {report.TotalUnrealizedPnL:N0}\n" +
                $"総合収支: {report.ComprehensivePnL:N0}\n" +
                $"精算後現金: {report.CashAfterSettlement:N0}";
        }

        RefreshShortfallState(report);
    }

    public void RefreshShortfallState(SettlementReport report)
    {
        bool hasShortfall = report.CashShortfall > 0.0;
        if (liquidationPanel != null) liquidationPanel.SetActive(hasShortfall);
        if (shortfallText != null)
        {
            shortfallText.text = hasShortfall
                ? $"資金不足: {report.CashShortfall:N0}（株式・資源・債券を売却して補填してください）"
                : string.Empty;
        }
    }

    public void OnClickConfirmAndClose()
    {
        SettlementManager.Instance?.ConfirmAndCloseSettlement();
    }
}