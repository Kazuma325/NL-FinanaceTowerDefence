using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class PortfolioRowUI : MonoBehaviour
{
    [Header("Display Texts")]
    [SerializeField] private TMP_Text assetTypeText;    // 株(現物) / 株(信買) / 株(空売) / 資源 など
    [SerializeField] private TMP_Text symbolText;       // 銘柄名
    [SerializeField] private TMP_Text quantityText;     // 保有数量
    [SerializeField] private TMP_Text avgPriceText;     // 平均取得単価
    [SerializeField] private TMP_Text currentPriceText; // 現在単価
    [SerializeField] private TMP_Text pnlText;          // 評価損益
    [SerializeField] private TMP_Text pnlRateText;      // 損益率

    [Header("Close Position Controls")]
    [SerializeField] private Slider qtySlider;
    [SerializeField] private TMP_InputField qtyInput;
    [SerializeField] private Button closeButton;        // ★ 1本化した決済・現金化ボタン
    [SerializeField] private TMP_Text closeButtonText;  // ★ 「売却」「買戻し」「決済」などのラベル
    [SerializeField] private Button infoButton;         // iマーク（取引ウィンドウを開く）

    [Header("Colors")]
    [SerializeField] private Color profitColor = new Color(0.2f, 0.85f, 0.45f, 1f);
    [SerializeField] private Color lossColor = new Color(0.95f, 0.3f, 0.3f, 1f);
    [SerializeField] private Color flatColor = new Color(0.85f, 0.85f, 0.85f, 1f);

    private Action<double> _onClose;
    private Action _onInfo;
    private bool _isInteger = true;

    private void Awake()
    {
        if (qtySlider != null && qtyInput != null)
        {
            qtySlider.onValueChanged.AddListener(val =>
            {
                string text = _isInteger ? Mathf.RoundToInt(val).ToString() : val.ToString("F1");
                qtyInput.SetTextWithoutNotify(text);
            });

            qtyInput.onEndEdit.AddListener(text =>
            {
                if (float.TryParse(text, out float val))
                {
                    val = Mathf.Clamp(val, qtySlider.minValue, qtySlider.maxValue);
                    qtySlider.SetValueWithoutNotify(val);
                    string formatted = _isInteger ? Mathf.RoundToInt(val).ToString() : val.ToString("F1");
                    qtyInput.SetTextWithoutNotify(formatted);
                }
            });
        }

        if (closeButton != null)
            closeButton.onClick.AddListener(() => _onClose?.Invoke(GetQuantity()));
        if (infoButton != null)
            infoButton.onClick.AddListener(() => _onInfo?.Invoke());
    }

    public void Setup(
        string assetTypeLabel,
        string symbol,
        string closeLabel,
        bool isIntegerQty,
        float holdingQuantity,
        bool allowPartialClose,
        Action<double> onClose,
        Action onInfo)
    {
        _isInteger = isIntegerQty;
        _onClose = onClose;
        _onInfo = onInfo;

        if (assetTypeText != null) assetTypeText.text = assetTypeLabel;
        if (symbolText != null) symbolText.text = symbol;
        if (closeButtonText != null) closeButtonText.text = closeLabel;

        // 部分決済できるものだけスライダー・入力欄を有効化し、最大値を保有数量に揃える
        if (qtySlider != null)
        {
            qtySlider.gameObject.SetActive(allowPartialClose);
            qtySlider.wholeNumbers = isIntegerQty;
            qtySlider.minValue = isIntegerQty ? 1f : 0.1f;
            qtySlider.maxValue = Mathf.Max(qtySlider.minValue, holdingQuantity);
            qtySlider.SetValueWithoutNotify(holdingQuantity); // デフォルトは全量（または minValue でもOK）
        }
        if (qtyInput != null)
        {
            qtyInput.gameObject.SetActive(allowPartialClose);
            qtyInput.SetTextWithoutNotify(isIntegerQty ? Mathf.RoundToInt(holdingQuantity).ToString() : holdingQuantity.ToString("F1"));
        }
    }

    public void UpdateValues(double quantity, double avgPrice, double currentPrice, double pnl, double pnlRatePercent)
    {
        if (quantityText != null)
            quantityText.text = _isInteger ? $"{quantity:N0}" : $"{quantity:F1}";
        if (avgPriceText != null)
            avgPriceText.text = avgPrice > 0 ? $"{avgPrice:N2}" : "-";
        if (currentPriceText != null)
            currentPriceText.text = $"{currentPrice:N2}";

        Color c = pnl > 1e-4 ? profitColor : (pnl < -1e-4 ? lossColor : flatColor);
        string sign = pnl > 0 ? "+" : "";

        if (pnlText != null)
        {
            pnlText.text = $"{sign}{pnl:N2}";
            pnlText.color = c;
        }
        if (pnlRateText != null)
        {
            pnlRateText.text = $"{sign}{pnlRatePercent:F2}%";
            pnlRateText.color = c;
        }
    }

    private double GetQuantity()
    {
        if (qtyInput != null && qtyInput.gameObject.activeSelf && double.TryParse(qtyInput.text, out double val) && val > 0)
            return _isInteger ? Math.Round(val) : val;
        return qtySlider != null ? qtySlider.value : 1.0;
    }
}