using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class QuestUI : MonoBehaviour
{
    public static QuestUI Instance { get; private set; }

    [Serializable]
    public class QuestTypeVisual
    {
        public QuestObjectiveType objectiveType;
        public Sprite cardBackgroundSprite;
        public Sprite questIconSprite;
    }

    [Header("Panel Aç / Kapa ve Slide Ayarları")]
    [Tooltip("Kayarak açılıp kapanacak görev panosunun RectTransform bileşeni")]
    [SerializeField] private RectTransform questPanelRect;
    [SerializeField] private Button closeQuestButton;
    [SerializeField] private Button toggleQuestButton;
    [SerializeField] private KeyCode toggleKey = KeyCode.Q;
    [SerializeField] private bool startOpen = false;

    [Header("Slide Pozisyon & Hız Ayarları (X Ekseni)")]
    [Tooltip("Panel açıkken ekranın solunda duracağı X koordinatı")]
    [SerializeField] private float openXPosition = 20f;
    [Tooltip("Panel kapalıyken ekranın dışında (daha solda) gizleneceği X koordinatı")]
    [SerializeField] private float closedXPosition = -550f;
    [SerializeField] private float slideDuration = 0.28f;

    [Header("Pano Container (Vertical Layout Group)")]
    [SerializeField] private Transform questListContainer;

    [Header("Tek Görev Kartı Prefabı")]
    [SerializeField] private QuestCardItem questCardPrefab;

    [Header("Görev Türüne Göre Varsayılan Arka Plan ve İkonlar")]
    [SerializeField] private List<QuestTypeVisual> typeVisuals = new List<QuestTypeVisual>();

    [Header("Ödül Uçuş Efekti (Para & Deterjan Hedefleri)")]
    [SerializeField] private RectTransform flyingEffectsLayer;
    [SerializeField] private RectTransform cashFlyTarget;
    [SerializeField] private RectTransform detergentFlyTarget;
    [SerializeField] private Sprite flyingCashSprite;
    [SerializeField] private Sprite flyingDetergentSprite;
    [SerializeField] private Vector2 flyingIconSize = new Vector2(48f, 48f);
    [SerializeField] private float flyDuration = 0.55f;

    private readonly List<QuestCardItem> _spawnedCards = new List<QuestCardItem>();
    private bool _isOpen;
    private Coroutine _slideCoroutine;

    public bool IsOpen => _isOpen;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else if (Instance != this) { Destroy(gameObject); return; }

        if (flyingEffectsLayer == null)
        {
            Canvas rootCanvas = GetComponentInParent<Canvas>();
            if (rootCanvas != null) flyingEffectsLayer = rootCanvas.rootCanvas.transform as RectTransform;
        }

        if (closeQuestButton != null)
        {
            closeQuestButton.onClick.RemoveListener(ClosePanel);
            closeQuestButton.onClick.AddListener(ClosePanel);
        }

        if (toggleQuestButton != null)
        {
            toggleQuestButton.onClick.RemoveListener(TogglePanel);
            toggleQuestButton.onClick.AddListener(TogglePanel);
        }
    }

    private void Start()
    {
        SetPanelOpen(startOpen, instant: true);
    }

    private void OnEnable()
    {
        QuestManager.OnQuestSlotsUpdated += RefreshBoard;
        RefreshBoard();
    }

    private void OnDisable()
    {
        QuestManager.OnQuestSlotsUpdated -= RefreshBoard;
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            TogglePanel();
        }
        else if (_isOpen && Input.GetKeyDown(KeyCode.Escape))
        {
            ClosePanel();
        }
    }

    public void TogglePanel() => SetPanelOpen(!_isOpen, instant: false);
    public void OpenPanel() => SetPanelOpen(true, instant: false);
    public void ClosePanel() => SetPanelOpen(false, instant: false);

    public void SetPanelOpen(bool open, bool instant = false)
    {
        _isOpen = open;

        if (_isOpen)
            RefreshBoard();

        if (questPanelRect == null) return;

        if (!questPanelRect.gameObject.activeSelf)
            questPanelRect.gameObject.SetActive(true);

        float targetX = _isOpen ? openXPosition : closedXPosition;

        if (_slideCoroutine != null)
        {
            StopCoroutine(_slideCoroutine);
            _slideCoroutine = null;
        }

        if (instant || slideDuration <= 0.001f)
        {
            Vector2 pos = questPanelRect.anchoredPosition;
            pos.x = targetX;
            questPanelRect.anchoredPosition = pos;
        }
        else
        {
            _slideCoroutine = StartCoroutine(SlidePanelRoutine(targetX));
        }
    }

    private IEnumerator SlidePanelRoutine(float targetX)
    {
        Vector2 startPos = questPanelRect.anchoredPosition;
        float startX = startPos.x;
        float elapsed = 0f;

        while (elapsed < slideDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / slideDuration);
            // Smooth cubic ease-out
            float ease = 1f - Mathf.Pow(1f - t, 3f);

            Vector2 pos = questPanelRect.anchoredPosition;
            pos.x = Mathf.Lerp(startX, targetX, ease);
            questPanelRect.anchoredPosition = pos;

            yield return null;
        }

        Vector2 finalPos = questPanelRect.anchoredPosition;
        finalPos.x = targetX;
        questPanelRect.anchoredPosition = finalPos;
        _slideCoroutine = null;
    }

    public void RefreshBoard()
    {
        if (QuestManager.Instance == null || questListContainer == null || questCardPrefab == null) return;

        var slots = QuestManager.Instance.ActiveSlots;

        while (_spawnedCards.Count < slots.Count)
        {
            QuestCardItem card = Instantiate(questCardPrefab, questListContainer);
            _spawnedCards.Add(card);
        }

        for (int i = 0; i < _spawnedCards.Count; i++)
        {
            if (i < slots.Count && slots[i] != null && slots[i].quest != null)
            {
                GetVisualsForType(slots[i].quest.objectiveType, out Sprite fallbackBg, out Sprite fallbackIcon);
                _spawnedCards[i].Bind(i, slots[i], fallbackBg, fallbackIcon);
            }
            else
            {
                _spawnedCards[i].gameObject.SetActive(false);
            }
        }
    }

    private void GetVisualsForType(QuestObjectiveType type, out Sprite bg, out Sprite icon)
    {
        for (int i = 0; i < typeVisuals.Count; i++)
        {
            if (typeVisuals[i] != null && typeVisuals[i].objectiveType == type)
            {
                bg = typeVisuals[i].cardBackgroundSprite;
                icon = typeVisuals[i].questIconSprite;
                return;
            }
        }
        bg = null;
        icon = null;
    }

    // --- ÖDÜL UÇUŞ ANİMASYONU (PARA & DETERJAN) ---

    public void SpawnRewardFlyEffect(Vector3 startWorldPos, QuestRewardType rewardType, int rewardAmount)
    {
        if (flyingEffectsLayer == null) return;

        bool isCash = rewardType == QuestRewardType.Cash;
        RectTransform targetRect = isCash ? cashFlyTarget : detergentFlyTarget;
        Sprite iconSprite = isCash ? flyingCashSprite : flyingDetergentSprite;

        if (targetRect == null || iconSprite == null) return;

        int pieceCount = Mathf.Clamp(rewardAmount >= 500 ? 10 : (rewardAmount >= 100 ? 7 : 5), 4, 12);

        for (int i = 0; i < pieceCount; i++)
        {
            float delay = i * 0.045f;
            StartCoroutine(FlySingleRewardRoutine(startWorldPos, targetRect, iconSprite, delay));
        }
    }

    private IEnumerator FlySingleRewardRoutine(Vector3 startWorldPos, RectTransform targetRect, Sprite sprite, float delay)
    {
        if (delay > 0f)
            yield return new WaitForSecondsRealtime(delay);

        GameObject go = new GameObject("FlyingQuestReward", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.SetParent(flyingEffectsLayer, false);
        rt.SetAsLastSibling();
        rt.sizeDelta = flyingIconSize;

        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = true;
        img.raycastTarget = false;

        Vector3 burstOffset = new Vector3(
            UnityEngine.Random.Range(-55f, 55f),
            UnityEngine.Random.Range(-35f, 45f),
            0f
        );
        Vector3 startPos = startWorldPos + burstOffset;
        rt.position = startPos;

        Vector3 midPoint = (startPos + targetRect.position) * 0.5f + new Vector3(
            UnityEngine.Random.Range(-90f, 90f),
            UnityEngine.Random.Range(40f, 110f),
            0f
        );

        float elapsed = 0f;
        while (elapsed < flyDuration)
        {
            if (targetRect == null) break;
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / flyDuration);
            float ease = t * t * (3f - 2f * t);

            Vector3 m1 = Vector3.Lerp(startPos, midPoint, ease);
            Vector3 m2 = Vector3.Lerp(midPoint, targetRect.position, ease);
            rt.position = Vector3.Lerp(m1, m2, ease);

            float scale = t < 0.2f
                ? Mathf.Lerp(0.4f, 1.15f, t / 0.2f)
                : Mathf.Lerp(1.15f, 0.75f, (t - 0.2f) / 0.8f);
            rt.localScale = Vector3.one * scale;

            yield return null;
        }

        if (targetRect != null)
            StartCoroutine(PunchTargetRoutine(targetRect));

        Destroy(go);
    }

    private IEnumerator PunchTargetRoutine(RectTransform target)
    {
        if (target == null) yield break;
        Vector3 baseScale = Vector3.one;
        target.localScale = baseScale * 1.18f;
        yield return new WaitForSecondsRealtime(0.07f);
        if (target != null)
            target.localScale = baseScale;
    }
    #if UNITY_EDITOR
    [ContextMenu("Eksik Tüm QuestObjectiveType Türlerini Listeye Ekle")]
    private void PopulateAllObjectiveTypes()
    {
        var existing = new HashSet<QuestObjectiveType>();
        for (int i = 0; i < typeVisuals.Count; i++)
        {
            if (typeVisuals[i] != null)
                existing.Add(typeVisuals[i].objectiveType);
        }

        foreach (QuestObjectiveType val in Enum.GetValues(typeof(QuestObjectiveType)))
        {
            if (!existing.Contains(val))
            {
                typeVisuals.Add(new QuestTypeVisual { objectiveType = val });
            }
        }

        UnityEditor.EditorUtility.SetDirty(this);
        Debug.Log($"[QuestUI] Toplam {typeVisuals.Count} görev türü listeye eklendi!");
    }
#endif
}