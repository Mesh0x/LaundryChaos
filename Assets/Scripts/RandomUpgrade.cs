using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class RandomUpgrade : MonoBehaviour
{
    public static RandomUpgrade Instance { get; private set; }

    [System.Serializable]
    public class UpgradeWeight
    {
        public SkillData skillData;
        [Tooltip("Gelmeme/gelme şansı ağırlığı. Değer ne kadar yüksekse o kadar sık seçilir.")]
        [Range(1, 100)] public int weight = 10;
    }

    [Header("Upgrade Havuzu ve Ağırlıklar")]
    [SerializeField] private List<UpgradeWeight> upgradePool = new();

    [Header("UI Elemanları")]
    [SerializeField] private Button button;
    [SerializeField] private TextMeshProUGUI buttonText;

    [Header("Maliyet Ayarları")]
    [SerializeField] private int baseCost = 100;
    [SerializeField] private float costMultiplier = 1.35f;

    [Header("Yetersiz Bakiye Efekti")]
    [SerializeField] private Color notEnoughColor = Color.red;
    [SerializeField] private float shakeDuration = 0.25f;
    [SerializeField] private float shakeMagnitude = 8f;

    private Dictionary<SkillData, int> skillLevels = new();
    private int totalUpgradesBought = 0;
    private Coroutine feedbackCoroutine;
    private Coroutine shakeCoroutine;

    private Color originalTextColor;
    private Vector3 originalButtonPos;
    private RectTransform buttonRect;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (button == null)
            button = GetComponent<Button>();

        if (button != null)
        {
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(OnUpgradeClicked);
            buttonRect = button.GetComponent<RectTransform>();
            if (buttonRect != null) originalButtonPos = buttonRect.localPosition;
        }

        if (buttonText != null)
        {
            originalTextColor = buttonText.color;
        }

        UpdateDefaultButtonText();
    }

    public int GetLevel(SkillData skill)
    {
        if (skill == null) return 0;
        return skillLevels.TryGetValue(skill, out int lvl) ? lvl : 0;
    }

    public float GetTotalEffectValue(SkillData.SkillEffectType type)
    {
        float totalBonus = 0f;
        foreach (var pair in skillLevels)
        {
            SkillData data = pair.Key;
            int lvl = pair.Value;

            if (data != null && data.effectType == type && lvl > 0)
            {
                int index = lvl - 1;
                if (data.levelsValue != null && index < data.levelsValue.Length)
                {
                    totalBonus += data.levelsValue[index];
                }
            }
        }
        return totalBonus;
    }

    public bool IsSkillUnlocked(SkillData.SkillEffectType type)
    {
        foreach (var pair in skillLevels)
        {
            if (pair.Key != null && pair.Key.effectType == type && pair.Value > 0)
                return true;
        }
        return false;
    }

    public int GetCurrentCost()
    {
        return Mathf.RoundToInt(baseCost * Mathf.Pow(costMultiplier, totalUpgradesBought));
    }

    private bool isProcessing = false;

    public void OnUpgradeClicked()
    {
        // Çift tıklamayı ve aynı frame'de peş peşe çalışmayı engeller
        if (isProcessing) return;

        int cost = GetCurrentCost();

        if (GameManager.Instance == null) return;

        // PARA YETERSİZSE
        if (GameManager.Instance.CurrentCash < cost)
        {
            TriggerNotEnoughFundsEffect();
            return;
        }

        List<UpgradeWeight> availableUpgrades = new();
        int totalWeight = 0;

        foreach (var item in upgradePool)
        {
            if (item.skillData == null) continue;

            int currentLevel = GetLevel(item.skillData);
            if (currentLevel < item.skillData.maxLevel)
            {
                availableUpgrades.Add(item);
                totalWeight += item.weight;
            }
        }

        if (availableUpgrades.Count == 0 || totalWeight <= 0)
        {
            if (buttonText != null) buttonText.text = "TÜMÜ MAX!";
            if (button != null) button.interactable = false;
            return;
        }

        int roll = Random.Range(0, totalWeight);
        int cumulative = 0;
        SkillData selectedSkill = null;

        foreach (var item in availableUpgrades)
        {
            cumulative += item.weight;
            if (roll < cumulative)
            {
                selectedSkill = item.skillData;
                break;
            }
        }

        if (selectedSkill == null) return;

        // Korumayı aç
        isProcessing = true;

        // Harcama
        GameManager.Instance.SpendCash(cost);

        if (!skillLevels.ContainsKey(selectedSkill))
            skillLevels[selectedSkill] = 0;

        skillLevels[selectedSkill]++;
        totalUpgradesBought++;

        // Devam eden sarsıntı varsa durdur
        if (shakeCoroutine != null)
        {
            StopCoroutine(shakeCoroutine);
            shakeCoroutine = null;
            if (buttonRect != null) buttonRect.localPosition = originalButtonPos;
        }

        if (feedbackCoroutine != null)
            StopCoroutine(feedbackCoroutine);
            
        feedbackCoroutine = StartCoroutine(ShowUpgradeFeedbackRoutine(selectedSkill.skillName));

        // Çok kısa bir süre sonra tekrar tıklamaya izin ver
        StartCoroutine(ResetProcessingRoutine());
    }

    private IEnumerator ResetProcessingRoutine()
    {
        yield return new WaitForSeconds(0.1f);
        isProcessing = false;
    }

    private void TriggerNotEnoughFundsEffect()
    {
        if (shakeCoroutine != null)
            StopCoroutine(shakeCoroutine);

        shakeCoroutine = StartCoroutine(ShakeAndRedRoutine());
    }

    private IEnumerator ShakeAndRedRoutine()
    {
        if (buttonText != null)
            buttonText.color = notEnoughColor;

        float elapsed = 0f;

        while (elapsed < shakeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            if (buttonRect != null)
            {
                float xOffset = Random.Range(-1f, 1f) * shakeMagnitude;
                buttonRect.localPosition = originalButtonPos + new Vector3(xOffset, 0f, 0f);
            }

            yield return null;
        }

        // Pozisyonu ve rengi ilk haline döndür
        if (buttonRect != null)
            buttonRect.localPosition = originalButtonPos;

        if (buttonText != null)
            buttonText.color = originalTextColor;

        shakeCoroutine = null;
    }

    private IEnumerator ShowUpgradeFeedbackRoutine(string upgradedSkillName)
    {
        if (buttonText != null)
        {
            buttonText.text = $"{upgradedSkillName} +1";
            buttonText.color = originalTextColor;
        }

        yield return new WaitForSeconds(3f);

        UpdateDefaultButtonText();
        feedbackCoroutine = null;
    }

    private void UpdateDefaultButtonText()
    {
        if (buttonText != null)
        {
            buttonText.text = $"${GetCurrentCost()}";
            buttonText.color = originalTextColor;
        }
    }
}