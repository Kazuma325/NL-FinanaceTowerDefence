using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class ConstructionCompanyEntry
{
    public string companyId;                  // 例: "alpha", "beta"
    public string companyName;                // 例: "アルファ建設"
    public FacilityData headquartersData;     // その会社の「本社」施設データ（一覧の先頭に表示）
    public List<FacilityData> facilities = new List<FacilityData>(); // その会社が建設できる他施設
}

public class BuildMenuUI : MonoBehaviour
{
    [Header("Companies Data")]
    [SerializeField] private List<ConstructionCompanyEntry> companies = new List<ConstructionCompanyEntry>();

    [Header("Company Tab UI (建設会社切替ボタン)")]
    [SerializeField] private Transform companyTabContainer;
    [SerializeField] private Button companyTabButtonPrefab; // 子に TextMeshProUGUI を持つ Button Prefab

    [Header("Facility List UI (建物一覧ボタン)")]
    [SerializeField] private Transform buttonContainer;
    [SerializeField] private Button facilityButtonPrefab;   // 子に TextMeshProUGUI を持つ Button Prefab

    [Header("Tab Visual Feedback (任意)")]
    [SerializeField] private Color selectedTabColor = new Color(1f, 0.9f, 0.4f, 1f);
    [SerializeField] private Color normalTabColor = Color.white;

    private int _selectedCompanyIndex = 0;
    private readonly List<Button> _companyTabButtons = new List<Button>();
    private bool _isSubscribed = false;

    private void Start()
    {
        SubscribeEvents();
        // ★ BuildMenuUI が持っている会社データを CompanyManager に事前登録
        if (CompanyManager.Instance != null)
        {
            foreach (var entry in companies)
            {
                if (string.IsNullOrEmpty(entry.companyId)) continue;
                if (CompanyManager.Instance.GetCompany(entry.companyId) == null)
                {
                    var company = new Company(entry.companyId, entry.companyName, CompanyType.Manufacturer);
                    CompanyManager.Instance.RegisterCompany(company);
                }
            }
        }
        BuildCompanyTabs();
        SelectCompany(0);
    }

    private void OnEnable()
    {
        SubscribeEvents();
    }

    private void OnDisable()
    {
        UnsubscribeEvents();
    }

    private void SubscribeEvents()
    {
        if (_isSubscribed) return;
        if (CompanyManager.Instance != null)
        {
            CompanyManager.Instance.OnCompanyUpdated += HandleCompanyUpdated;
            _isSubscribed = true;
        }
    }

    private void UnsubscribeEvents()
    {
        if (!_isSubscribed) return;
        if (CompanyManager.Instance != null)
        {
            CompanyManager.Instance.OnCompanyUpdated -= HandleCompanyUpdated;
        }
        _isSubscribed = false;
    }

    private void HandleCompanyUpdated(Company company)
    {
        BuildButtons();
    }

    // 建設会社タブボタンを生成
    public void BuildCompanyTabs()
    {
        if (companyTabContainer == null || companyTabButtonPrefab == null) return;

        for (int i = companyTabContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(companyTabContainer.GetChild(i).gameObject);
        }
        _companyTabButtons.Clear();

        for (int i = 0; i < companies.Count; i++)
        {
            int index = i;
            var company = companies[i];

            Button tabBtn = Instantiate(companyTabButtonPrefab, companyTabContainer);
            TMP_Text label = tabBtn.GetComponentInChildren<TMP_Text>();
            if (label != null)
            {
                label.text = company.companyName;
            }

            tabBtn.onClick.AddListener(() => SelectCompany(index));
            _companyTabButtons.Add(tabBtn);
        }
    }

    // 建設会社を切り替え
    public void SelectCompany(int index)
    {
        if (companies.Count == 0) return;
        _selectedCompanyIndex = Mathf.Clamp(index, 0, companies.Count - 1);

        // 選択中タブの色を更新
        for (int i = 0; i < _companyTabButtons.Count; i++)
        {
            var img = _companyTabButtons[i].GetComponent<Image>();
            if (img != null)
            {
                img.color = (i == _selectedCompanyIndex) ? selectedTabColor : normalTabColor;
            }
        }

        // 配置モードを一度解除してからリストを再構築
        FacilityPlacementController.Instance?.CancelPlacementMode();
        BuildButtons();
    }

    // 現在選択中の会社の施設ボタン一覧を生成
    public void BuildButtons()
    {
        if (buttonContainer == null || facilityButtonPrefab == null) return;
        if (companies.Count == 0) return;

        for (int i = buttonContainer.childCount - 1; i >= 0; i--)
        {
            Destroy(buttonContainer.GetChild(i).gameObject);
        }

        var company = companies[_selectedCompanyIndex];

        // 1. 先頭に「本社」を表示
        // 先頭の本社ボタンも companyId を渡して作成
        if (company.headquartersData != null)
        {
            // すでに本社が建っている場合に2つ目を建てさせたくない場合は isUnlocked: !hasHeadquarters にすることもできます
            CreateFacilityButton(company.headquartersData, company.companyId, isUnlocked: true, isHeadquarters: true);
        }

        // 2. 続けて他施設を表示（ステップ4でここを「本社建設済み判定」に繋ぎます）
        bool hasHeadquarters = CompanyManager.Instance != null && CompanyManager.Instance.HasHeadquarters(company.companyId);
        foreach (var data in company.facilities)
        {
            if (data == null) continue;
            CreateFacilityButton(data, company.companyId, isUnlocked: hasHeadquarters, isHeadquarters: false);
        }
    }

    private void CreateFacilityButton(FacilityData data, string companyId, bool isUnlocked, bool isHeadquarters)
    {
        Button btn = Instantiate(facilityButtonPrefab, buttonContainer);
        btn.interactable = isUnlocked;

        TMP_Text label = btn.GetComponentInChildren<TMP_Text>();
        if (label != null)
        {
            string prefix = isHeadquarters ? "[本社] " : "";
            string lockSuffix = isUnlocked ? "" : "\n(要本社)";
            label.text = $"{prefix}{data.displayName}\n${data.cashCost:N0}{lockSuffix}";
        }

        FacilityData capturedData = data;
        string capturedCompanyId = companyId;
        bool capturedIsHq = isHeadquarters;
        btn.onClick.AddListener(() =>
        {
            if (FacilityPlacementController.Instance == null) return;
            FacilityPlacementController.Instance.EnterPlacementMode(capturedData, capturedCompanyId, capturedIsHq);
        });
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