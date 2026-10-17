using UnityEngine;
using UnityEngine.UI;
using TMPro;

[RequireComponent(typeof(Button))]
public class WorkerUpgradeButton : MonoBehaviour
{
    [Header("İşçi Yetenek Datası")]
    [SerializeField] private SkillData workerSpeedSkill;
    
    [Header("Maliyet Ayarları")]
    [SerializeField] private int baseCost = 40;
    [SerializeField] private float costMultiplier = 1.35f;

    [Header("UI Elementleri")]
    [SerializeField] private TextMeshProUGUI buttonText;
    
    private Button _button;

    private void Start()
    {
        _button = GetComponent<Button>();
        _button.onClick.AddListener(OnUpgradeClicked);
        UpdateButtonUI();
    }

    private void OnUpgradeClicked()
    {
        if (UpgradeManager.Instance == null || workerSpeedSkill == null) return;

        bool success = UpgradeManager.Instance.TryUpgrade(workerSpeedSkill, baseCost, costMultiplier);
        if (success)
        {
            UpdateButtonUI();
        }
        else
        {
            // Yetersiz para görsel efekti eklenebilir
            Debug.LogWarning("İşçi geliştirmesi için yetersiz bakiye!");
        }
    }

    private void UpdateButtonUI()
    {
        if (buttonText == null || workerSpeedSkill == null || UpgradeManager.Instance == null) return;

        int currentLevel = UpgradeManager.Instance.GetLevel(workerSpeedSkill);
        if (currentLevel >= workerSpeedSkill.maxLevel)
        {
            buttonText.text = "İşçi Hızı MAX";
            _button.interactable = false;
        }
        else
        {
            int cost = UpgradeManager.Instance.GetCost(workerSpeedSkill, baseCost, costMultiplier);
            buttonText.text = $"İşçiyi Hızlandır\n(Seviye {currentLevel}/{workerSpeedSkill.maxLevel})\n${cost}";
        }
    }
}