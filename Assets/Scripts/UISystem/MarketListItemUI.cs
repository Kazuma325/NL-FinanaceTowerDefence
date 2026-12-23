using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MarketListItemUI : MonoBehaviour
{
    [SerializeField] private Button button;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text valueText;

    public void Setup(string title, string value, Action onClick)
    {
        if (titleText != null) titleText.text = title;
        if (valueText != null) valueText.text = value;

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            if (onClick != null)
            {
                button.onClick.AddListener(() => onClick());
            }
        }
    }

    public void UpdateValue(string value)
    {
        if (valueText != null) valueText.text = value;
    }
}