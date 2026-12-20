using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BuildMenuUI : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private List<FacilityData> buildableFacilities = new List<FacilityData>();

    [Header("UI References")]
    [SerializeField] private Transform buttonContainer;
    [SerializeField] private Button facilityButtonPrefab; // 子に TextMeshProUGUI を持つ Button Prefab

    private void Start()
    {
        BuildButtons();
    }

    public void BuildButtons()
    {
        if (buttonContainer == null || facilityButtonPrefab == null) return;

        // 既存の子をクリア
        for (int i = buttonContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(buttonContainer.GetChild(i).gameObject);
        }

        foreach (var data in buildableFacilities)
        {
            if (data == null) continue;

            Button btn = Instantiate(facilityButtonPrefab, buttonContainer);
            TMP_Text label = btn.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.text = $"{data.displayName}\n${data.cashCost:N0}";
            }

            FacilityData capturedData = data;
            btn.onClick.AddListener(() => OnClickFacilityButton(capturedData));
        }
    }

    private void OnClickFacilityButton(FacilityData data)
    {
        if (FacilityPlacementController.Instance == null) return;
        FacilityPlacementController.Instance.EnterPlacementMode(data);
    }

    public void OnClickCancelBuild()
    {
        FacilityPlacementController.Instance?.CancelPlacementMode();
    }
}