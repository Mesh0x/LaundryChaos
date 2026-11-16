using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;

[RequireComponent(typeof(BoxCollider2D))]
public class RoomUnlockZone : MonoBehaviour
{
    public static event Action OnAnyRoomUnlocked;

    public enum ConditionType
    {
        MinMachines,
        MinTotalWorkers,
        MinUnlockedSkills,
        MinWashedLaundries
    }

    [Serializable]
    public class UnlockCondition
    {
        public ConditionType type;
        public int requiredAmount = 1;
        [Tooltip("Boş bırakılırsa otomatik Türkçe/İngilizce açıklama üretir")]
        public string customLabel;
    }

    [Header("Oda Kimliği & Sıralama")]
    [Tooltip("PlayerPrefs için benzersiz oda anahtarı (Örn: Room_Dryer_Unlocked, Room_Iron_Unlocked)")]
    [SerializeField] private string roomSaveKey = "Room_Dryer_Unlocked";
    [SerializeField] private string roomDisplayName = "Dryer Room";
    [SerializeField] private bool defaultUnlocked = false;

    [Tooltip("Bu odadan ÖNCE açılması zorunlu olan odayı buraya sürükle (Sıralı açılış için)")]
    [SerializeField] private RoomUnlockZone previousRoom;

    [Header("Ekstra Açılış Şartları (Opsiyonel)")]
    [SerializeField] private List<UnlockCondition> unlockConditions = new List<UnlockCondition>();

    [Header("Maliyet")]
    [SerializeField] private int cashCost = 5000;
    [SerializeField] private int detergentCost = 0;

    [Header("World-Space Görseller (Canvas Yok)")]
    [SerializeField] private SpriteRenderer roomDarkOverlay;
    [SerializeField] private Transform lockVisualRoot;
    [SerializeField] private TextMeshPro costText;

    [Header("Açılacak Odanın İçeriği")]
    [SerializeField] private GameObject roomContentRoot;

    [Header("Juice & FX")]
    [SerializeField] private AudioSource unlockSound;
    [SerializeField] private ParticleSystem unlockFX;

    private bool _isUnlocked = false;
    private bool _initialized = false;
    private Vector3 _origLockScale;
    private float _nextRefreshTime;

    public string RoomDisplayName => string.IsNullOrWhiteSpace(roomDisplayName) ? gameObject.name : roomDisplayName;

    public bool IsUnlocked
    {
        get
        {
            if (!_initialized) InitializeState();
            return _isUnlocked;
        }
    }

    private void Awake()
    {
        InitializeState();
        ApplyRoomState();
    }

    private void OnEnable()
    {
        OnAnyRoomUnlocked += HandleExternalStateChanged;
        GameManager.OnCashChanged += HandleIntChanged;
        GameManager.OnDetergentChanged += HandleIntChanged;
        QuestManager.OnQuestSlotsUpdated += HandleExternalStateChanged;
    }

    private void OnDisable()
    {
        OnAnyRoomUnlocked -= HandleExternalStateChanged;
        GameManager.OnCashChanged -= HandleIntChanged;
        GameManager.OnDetergentChanged -= HandleIntChanged;
        QuestManager.OnQuestSlotsUpdated -= HandleExternalStateChanged;
    }

    private void HandleIntChanged(int _) => UpdateCostDisplay();
    private void HandleExternalStateChanged() => UpdateCostDisplay();

    private void InitializeState()
    {
        if (_initialized) return;
        _initialized = true;

        if (lockVisualRoot != null)
            _origLockScale = lockVisualRoot.localScale;

        if (defaultUnlocked)
        {
            _isUnlocked = true;
        }
        else
        {
            _isUnlocked = PlayerPrefs.GetInt(roomSaveKey, 0) == 1;
        }
    }

    private void Start()
    {
        UpdateCostDisplay();
        OnAnyRoomUnlocked?.Invoke();
    }

    private void Update()
    {
        if (_isUnlocked) return;

        // Şart durumlarını periyodik tazele (işçi/makine/skill değişiklikleri anında yansısın)
        if (Time.unscaledTime >= _nextRefreshTime)
        {
            _nextRefreshTime = Time.unscaledTime + 0.5f;
            UpdateCostDisplay();
        }
    }

    public bool ArePrerequisitesMet(out string blockReason)
    {
        // 1. Sıra Kontrolü: Önceki oda açık mı?
        if (previousRoom != null && !previousRoom.IsUnlocked)
        {
            blockReason = $"Unlock {previousRoom.RoomDisplayName} First";
            return false;
        }

        // 2. Ekstra Şartlar Kontrolü
        if (unlockConditions != null)
        {
            for (int i = 0; i < unlockConditions.Count; i++)
            {
                UnlockCondition cond = unlockConditions[i];
                if (cond == null) continue;

                int current = GetConditionCurrentValue(cond.type);
                if (current < cond.requiredAmount)
                {
                    blockReason = FormatConditionText(cond, current);
                    return false;
                }
            }
        }

        blockReason = string.Empty;
        return true;
    }

    private int GetConditionCurrentValue(ConditionType type)
    {
        switch (type)
        {
            case ConditionType.MinMachines:
                return WashingMachineManager.Instance != null
                    ? WashingMachineManager.Instance.BoughtMachineCount
                    : PlayerPrefs.GetInt("Bought_Machines", 1);

            case ConditionType.MinTotalWorkers:
                if (CharacterManager.Instance != null)
                {
                    var counts = CharacterManager.Instance.GetAllCharacterCounts();
                    int total = 0;
                    foreach (var v in counts.Values) total += v;
                    return total;
                }
                return 0;

            case ConditionType.MinUnlockedSkills:
                return PlayerPrefs.GetInt($"QuestStat_Total_{QuestObjectiveType.UnlockAnySkillCount}", 0);

            case ConditionType.MinWashedLaundries:
                return GameManager.Instance != null
                    ? GameManager.Instance.TotalLaundriesWashed
                    : 0;

            default:
                return 0;
        }
    }

    private static string FormatConditionText(UnlockCondition cond, int current)
    {
        if (!string.IsNullOrWhiteSpace(cond.customLabel))
            return $"{cond.customLabel} ({current}/{cond.requiredAmount})";

        return cond.type switch
        {
            ConditionType.MinMachines => $"Machines: {current}/{cond.requiredAmount}",
            ConditionType.MinTotalWorkers => $"Workers: {current}/{cond.requiredAmount}",
            ConditionType.MinUnlockedSkills => $"Skills: {current}/{cond.requiredAmount}",
            ConditionType.MinWashedLaundries => $"Washed: {current}/{cond.requiredAmount}",
            _ => $"{current}/{cond.requiredAmount}"
        };
    }

    private void OnMouseDown()
    {
        if (IsUnlocked) return;
        TryPurchaseRoom();
    }

    private void TryPurchaseRoom()
    {
        if (GameManager.Instance == null) return;

        // Önce sıra ve şart kontrolü
        if (!ArePrerequisitesMet(out _))
        {
            UpdateCostDisplay();
            StartCoroutine(DeniedJuiceRoutine());
            return;
        }

        bool hasEnoughCash = GameManager.Instance.CurrentCash >= cashCost;
        bool hasEnoughDetergent = GameManager.Instance.CurrentDetergent >= detergentCost;

        if (hasEnoughCash && hasEnoughDetergent)
        {
            if (cashCost > 0) GameManager.Instance.SpendCash(cashCost);
            if (detergentCost > 0) GameManager.Instance.SpendDetergent(detergentCost);

            _isUnlocked = true;
            PlayerPrefs.SetInt(roomSaveKey, 1);
            PlayerPrefs.Save();

            OnAnyRoomUnlocked?.Invoke();
            QuestManager.Instance?.NotifyProgress(QuestObjectiveType.UnlockRoom, 1);
            StartCoroutine(UnlockSequenceRoutine());
        }
        else
        {
            StartCoroutine(DeniedJuiceRoutine());
        }
    }

    private IEnumerator UnlockSequenceRoutine()
    {
        if (unlockSound != null) unlockSound.Play();
        if (unlockFX != null) unlockFX.Play();

        if (lockVisualRoot != null)
        {
            float elapsed = 0f;
            float dur = 0.2f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                lockVisualRoot.localScale = Vector3.Lerp(_origLockScale, Vector3.zero, elapsed / dur);
                yield return null;
            }
        }

        ApplyRoomState();
    }

    private void ApplyRoomState()
    {
        if (_isUnlocked)
        {
            if (TryGetComponent<Collider2D>(out var col)) col.enabled = false;
            if (lockVisualRoot != null) lockVisualRoot.gameObject.SetActive(false);
            if (costText != null) costText.gameObject.SetActive(false);
            if (roomDarkOverlay != null) roomDarkOverlay.gameObject.SetActive(false);
            if (roomContentRoot != null) roomContentRoot.SetActive(true);
        }
        else
        {
            if (TryGetComponent<Collider2D>(out var col)) col.enabled = true;
            if (lockVisualRoot != null) lockVisualRoot.gameObject.SetActive(true);
            if (costText != null) costText.gameObject.SetActive(true);
            if (roomDarkOverlay != null) roomDarkOverlay.gameObject.SetActive(true);
            if (roomContentRoot != null) roomContentRoot.SetActive(false);
        }
    }

    private void UpdateCostDisplay()
    {
        if (costText == null || _isUnlocked) return;

        bool prereqsMet = ArePrerequisitesMet(out string blockReason);

        string costLine;
        if (detergentCost > 0 && cashCost > 0)
            costLine = $"<color=#00E5FF>${cashCost}</color>\n<color=#FFD700>{detergentCost} Det</color>";
        else if (cashCost > 0)
            costLine = $"<color=#00E5FF>${cashCost}</color>";
        else
            costLine = $"<color=#FFD700>{detergentCost} Det</color>";

        if (!prereqsMet)
        {
            costText.text = $"<color=#FF5252>{blockReason}</color>\n{costLine}";
        }
        else
        {
            costText.text = costLine;
        }
    }

    private IEnumerator DeniedJuiceRoutine()
    {
        if (lockVisualRoot == null) yield break;

        float elapsed = 0f;
        float dur = 0.25f;
        Vector3 origPos = lockVisualRoot.localPosition;

        while (elapsed < dur)
        {
            elapsed += Time.deltaTime;
            float shakeX = UnityEngine.Random.Range(-0.08f, 0.08f);
            lockVisualRoot.localPosition = origPos + new Vector3(shakeX, 0f, 0f);
            yield return null;
        }

        lockVisualRoot.localPosition = origPos;
    }
}