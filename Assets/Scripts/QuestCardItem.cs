using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class QuestCardItem : MonoBehaviour
{
    [Header("Kart Arka Plan & İkon Alanları")]
    [SerializeField] private Button claimButton;
    [SerializeField] private Image cardBackground;
    [SerializeField] private Image questIconImage;

    [Header("Görev Başlığı, İlerleme Çubuğu ve Sayı Texti")]
    [SerializeField] private TextMeshProUGUI questTitleText;
    [SerializeField] private Image progressBarFill;
    [SerializeField] private TextMeshProUGUI progressCountText;

    [Header("Ödül Alanı (İkon + Miktar Texti)")]
    [SerializeField] private Image rewardIconImage;
    [SerializeField] private TextMeshProUGUI rewardAmountText;
    [SerializeField] private Sprite cashRewardSprite;
    [SerializeField] private Sprite detergentRewardSprite;

    [Header("İlerleme Çubuğu ve Ödül Yazı Renkleri")]
    [SerializeField] private Color barFillingColor = new Color(0.25f, 0.78f, 0.96f, 1f);
    [SerializeField] private Color barCompleteColor = new Color(0.32f, 0.92f, 0.36f, 1f);
    [SerializeField] private Color cashRewardTextColor = new Color(0.45f, 1f, 0.55f, 1f);
    [SerializeField] private Color detergentRewardTextColor = new Color(0.35f, 0.88f, 1f, 1f);

    private int _slotIndex;
    private QuestManager.ActiveQuestSlot _boundSlot;
    private Sprite _fallbackBg;
    private Sprite _fallbackIcon;
    private Sprite _defaultBackgroundSprite;
    private Vector3 _originalScale;
    private Coroutine _pulseRoutine;

    private void Awake()
    {
        _originalScale = transform.localScale;
        if (claimButton == null) claimButton = GetComponent<Button>();
        if (cardBackground != null) _defaultBackgroundSprite = cardBackground.sprite;

        if (claimButton != null)
        {
            claimButton.transition = Selectable.Transition.None;
            claimButton.onClick.RemoveAllListeners();
            claimButton.onClick.AddListener(OnCardClicked);
        }
    }

    private void OnEnable()
    {
        LocalizationManager.OnLanguageChanged += RefreshLocalizedTexts;
    }

    private void OnDisable()
    {
        LocalizationManager.OnLanguageChanged -= RefreshLocalizedTexts;
    }

    private void RefreshLocalizedTexts()
    {
        if (_boundSlot != null && _boundSlot.quest != null)
        {
            Bind(_slotIndex, _boundSlot, _fallbackBg, _fallbackIcon);
        }
    }

    public void Bind(
        int slotIndex,
        QuestManager.ActiveQuestSlot slotData,
        Sprite fallbackTypeBackground = null,
        Sprite fallbackTypeIcon = null)
    {
        _slotIndex = slotIndex;
        _boundSlot = slotData;
        _fallbackBg = fallbackTypeBackground;
        _fallbackIcon = fallbackTypeIcon;

        if (slotData == null || slotData.quest == null)
        {
            gameObject.SetActive(false);
            return;
        }

        gameObject.SetActive(true);
        QuestData quest = slotData.quest;

        int current = slotData.currentProgress;
        int target = Mathf.Max(1, quest.targetAmount);
        bool isReady = slotData.IsCompleted;

        if (cardBackground != null)
        {
            Sprite resolvedBg = quest.customBackgroundSprite != null
                ? quest.customBackgroundSprite
                : (fallbackTypeBackground != null ? fallbackTypeBackground : _defaultBackgroundSprite);

            cardBackground.sprite = resolvedBg;
        }

        if (questIconImage != null)
        {
            Sprite resolvedIcon = quest.customIconSprite != null
                ? quest.customIconSprite
                : fallbackTypeIcon;

            if (resolvedIcon != null)
            {
                questIconImage.sprite = resolvedIcon;
                questIconImage.preserveAspect = true;
                questIconImage.gameObject.SetActive(true);
            }
            else
            {
                questIconImage.gameObject.SetActive(false);
            }
        }

        if (questTitleText != null)
        {
            questTitleText.text = GetLocalizedQuestTitle(quest);
        }

        float ratio = Mathf.Clamp01((float)current / target);
        if (progressBarFill != null)
        {
            progressBarFill.fillAmount = ratio;
            progressBarFill.color = isReady ? barCompleteColor : barFillingColor;
        }

        if (progressCountText != null)
        {
            progressCountText.text = isReady ? Loc.Get("ui_quest_claim") : $"{current}/{target}";
        }

        bool isCash = slotData.rewardType == QuestRewardType.Cash;
        if (rewardAmountText != null)
        {
            rewardAmountText.text = isCash
                ? $"+${FormatNumber(slotData.rewardAmount)}"
                : $"+{FormatNumber(slotData.rewardAmount)}";
            rewardAmountText.color = isCash ? cashRewardTextColor : detergentRewardTextColor;
        }

        if (rewardIconImage != null)
        {
            Sprite targetRewardSprite = isCash ? cashRewardSprite : detergentRewardSprite;
            if (targetRewardSprite != null)
            {
                rewardIconImage.sprite = targetRewardSprite;
                rewardIconImage.preserveAspect = true;
                rewardIconImage.gameObject.SetActive(true);
            }
            else
            {
                rewardIconImage.gameObject.SetActive(false);
            }
        }

        if (claimButton != null)
            claimButton.interactable = isReady;

        if (isReady && _pulseRoutine == null)
        {
            _pulseRoutine = StartCoroutine(PulseRoutine());
        }
        else if (!isReady && _pulseRoutine != null)
        {
            StopCoroutine(_pulseRoutine);
            _pulseRoutine = null;
            transform.localScale = _originalScale;
        }
    }

    private static string GetLocalizedQuestTitle(QuestData quest)
    {
        if (quest == null) return string.Empty;
        string rawName = quest.name.Replace(" (Loop)", "").Trim();
        string clean = Regex.Replace(rawName.ToLowerInvariant(), @"[^a-z0-9]+", "_").Trim('_');
        if (clean.Length > 32) clean = clean.Substring(0, 32).TrimEnd('_');
        string key = $"so_questdata_{clean}_questtitle";
        string translated = Loc.Get(key);
        return translated == key ? quest.questTitle : translated;
    }

    private void OnCardClicked()
    {
        if (QuestManager.Instance != null && QuestManager.Instance.TryClaimSlot(_slotIndex))
        {
            StartCoroutine(PunchRoutine());
        }
    }

    private string FormatNumber(int value)
    {
        if (value >= 1000000) return $"{value / 1000000f:0.#}M";
        if (value >= 1000) return $"{value / 1000f:0.#}K";
        return value.ToString();
    }

    private IEnumerator PulseRoutine()
    {
        while (true)
        {
            float s = 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.03f;
            transform.localScale = _originalScale * s;
            yield return null;
        }
    }

    private IEnumerator PunchRoutine()
    {
        transform.localScale = _originalScale * 1.1f;
        yield return new WaitForSecondsRealtime(0.08f);
        transform.localScale = _originalScale;
    }
}