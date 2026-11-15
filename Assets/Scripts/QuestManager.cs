using System;
using System.Collections.Generic;
using UnityEngine;

public enum QuestRewardType
{
    Cash,
    Detergent
}

public class QuestManager : MonoBehaviour
{
    public static QuestManager Instance { get; private set; }

    [Serializable]
    public class ActiveQuestSlot
    {
        public QuestData quest;
        public int currentProgress;
        public QuestRewardType rewardType;
        public int rewardAmount;
        public bool steamNotified;

        public bool IsCompleted => quest != null && currentProgress >= quest.targetAmount;
    }

    [Serializable]
    public class CumulativeSteamAchievement
    {
        public string title;
        public QuestObjectiveType objectiveType;
        public int requiredTotalAmount;
        public string steamAchievementApiName;
    }

    [Header("Pano Ayarı")]
    [SerializeField] private int activeSlotCount = 3;

    [Header("Görev Veritabanı")]
    [SerializeField] private List<QuestData> tutorialQuests = new List<QuestData>();
    [SerializeField] private List<QuestData> dynamicQuestPool = new List<QuestData>();

    [Header("Genel İstatistik Steam Başarımları (Opsiyonel)")]
    [Tooltip("Aktif görev olmasa bile toplam sayıya ulaşınca açılacak Steam başarımları")]
    [SerializeField] private List<CumulativeSteamAchievement> cumulativeAchievements = new List<CumulativeSteamAchievement>();

    [Header("Ödül Denge Ayarları")]
    [Range(0f, 1f)]
    [SerializeField] private float detergentRewardChance = 0.45f;

    private readonly List<ActiveQuestSlot> _activeSlots = new List<ActiveQuestSlot>();
    private int _tutorialIndex = 0;
    private int _lastKnownCash = -1;

    private const string TUTORIAL_INDEX_KEY = "Quest_TutorialIndex";

    public IReadOnlyList<ActiveQuestSlot> ActiveSlots => _activeSlots;
    public static event Action OnQuestSlotsUpdated;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        LoadAllSlots();
    }

    private void Start()
    {
        if (GameManager.Instance != null)
            _lastKnownCash = GameManager.Instance.CurrentCash;

        FillEmptySlots();
        OnQuestSlotsUpdated?.Invoke();
    }

    private void OnEnable()
    {
        GameManager.OnTotalCollectedChanged += HandleLaundryCollected;
        GameManager.OnCashChanged += HandleCashChanged;
        WashingMachineManager.OnMachineBought += HandleMachineBought;
        RoomUnlockZone.OnAnyRoomUnlocked += HandleRoomUnlocked;
        IroningZone.OnAnyLaundryIroned += HandleLaundryIroned;
        LaundryBomb.OnAnyLaundryDried += HandleLaundryDried;
    }

    private void OnDisable()
    {
        GameManager.OnTotalCollectedChanged -= HandleLaundryCollected;
        GameManager.OnCashChanged -= HandleCashChanged;
        WashingMachineManager.OnMachineBought -= HandleMachineBought;
        RoomUnlockZone.OnAnyRoomUnlocked -= HandleRoomUnlocked;
        IroningZone.OnAnyLaundryIroned -= HandleLaundryIroned;
        LaundryBomb.OnAnyLaundryDried -= HandleLaundryDried;
    }

    // --- OYUN OLAY DİNLEYİCİLERİ ---

    private void HandleLaundryCollected(int total) => AddProgressToType(QuestObjectiveType.WashLaundries, 1);

    private void HandleCashChanged(int newCash)
    {
        if (_lastKnownCash >= 0 && newCash > _lastKnownCash)
        {
            AddProgressToType(QuestObjectiveType.CollectCash, newCash - _lastKnownCash);
        }
        _lastKnownCash = newCash;
    }

    private void HandleMachineBought() => AddProgressToType(QuestObjectiveType.BuyMachines, 1);
    private void HandleRoomUnlocked() => AddProgressToType(QuestObjectiveType.UnlockRoom, 1);
    private void HandleLaundryIroned() => AddProgressToType(QuestObjectiveType.IronLaundries, 1);
    private void HandleLaundryDried() => AddProgressToType(QuestObjectiveType.DryLaundries, 1);

    public void NotifyWorkerHired() => AddProgressToType(QuestObjectiveType.HireWorkers, 1);
    public void NotifyBoxPacked() => AddProgressToType(QuestObjectiveType.PackBoxes, 1);
    public void NotifyCleanLaundryDelivered() => AddProgressToType(QuestObjectiveType.CleanLaundries, 1);
    public void NotifyTruckSent() => AddProgressToType(QuestObjectiveType.SendTrucks, 1);

    // --- İLERLEME & STEAM ACHIEVEMENT TETİKLEME ---

    public void AddProgressToType(QuestObjectiveType type, int amount)
    {
        if (amount <= 0) return;

        // 1. Genel kümülatif sayacı güncelle ve Steam başarımı varsa kontrol et
        UpdateCumulativeStatAndSteam(type, amount);

        // 2. Aktif görev slotlarını güncelle
        bool changed = false;

        for (int i = 0; i < _activeSlots.Count; i++)
        {
            var slot = _activeSlots[i];
            if (slot == null || slot.quest == null || slot.IsCompleted) continue;

            if (slot.quest.objectiveType == type)
            {
                slot.currentProgress = Mathf.Min(slot.currentProgress + amount, slot.quest.targetAmount);

                if (slot.IsCompleted && !slot.steamNotified)
                {
                    slot.steamNotified = true;
                   // QuestSteamBridge.UnlockAchievement(slot.quest.steamAchievementApiName);
                }

                SaveSlot(i);
                changed = true;
            }
        }

        if (changed)
            OnQuestSlotsUpdated?.Invoke();
    }

    private void UpdateCumulativeStatAndSteam(QuestObjectiveType type, int amount)
    {
        string statKey = $"QuestStat_Total_{type}";
        int newTotal = PlayerPrefs.GetInt(statKey, 0) + amount;
        PlayerPrefs.SetInt(statKey, newTotal);

        for (int i = 0; i < cumulativeAchievements.Count; i++)
        {
            var ach = cumulativeAchievements[i];
            if (ach != null && ach.objectiveType == type && newTotal >= ach.requiredTotalAmount)
            {
               // QuestSteamBridge.UnlockAchievement(ach.steamAchievementApiName);
            }
        }
    }

    public bool TryClaimSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= _activeSlots.Count) return false;
        var slot = _activeSlots[slotIndex];
        if (slot == null || !slot.IsCompleted) return false;

        if (!slot.steamNotified)
        {
            slot.steamNotified = true;
           // QuestSteamBridge.UnlockAchievement(slot.quest.steamAchievementApiName);
        }

        if (slot.rewardType == QuestRewardType.Cash)
        {
            if (GameManager.Instance != null) GameManager.Instance.AddCashOnly(slot.rewardAmount);
            if (SoundManager.Instance != null) SoundManager.Instance.PlayCashSound();
        }
        else
        {
            if (GameManager.Instance != null) GameManager.Instance.AddDetergent(slot.rewardAmount);
            if (SoundManager.Instance != null) SoundManager.Instance.PlayUpgradeSound();
        }

        _activeSlots[slotIndex] = CreateNextQuestSlot();
        SaveSlot(slotIndex);
        OnQuestSlotsUpdated?.Invoke();
        return true;
    }

    private void FillEmptySlots()
    {
        while (_activeSlots.Count < activeSlotCount)
        {
            int idx = _activeSlots.Count;
            _activeSlots.Add(CreateNextQuestSlot());
            SaveSlot(idx);
        }
    }

    private ActiveQuestSlot CreateNextQuestSlot()
    {
        QuestData selected = null;

        if (_tutorialIndex < tutorialQuests.Count)
        {
            selected = tutorialQuests[_tutorialIndex];
            _tutorialIndex++;
            PlayerPrefs.SetInt(TUTORIAL_INDEX_KEY, _tutorialIndex);
        }
        else
        {
            selected = GetValidRandomQuest();
        }

        if (selected == null) return null;

        bool giveDetergent = UnityEngine.Random.value < detergentRewardChance;
        int machineMult = WashingMachineManager.Instance != null ? Mathf.Max(1, WashingMachineManager.Instance.BoughtMachineCount) : 1;

        ActiveQuestSlot newSlot = new ActiveQuestSlot
        {
            quest = selected,
            currentProgress = 0,
            steamNotified = false
        };

        if (giveDetergent)
        {
            newSlot.rewardType = QuestRewardType.Detergent;
            int rawDet = Mathf.RoundToInt((selected.baseRewardWeight / 8f) * (1f + (_tutorialIndex * 0.15f)));
            newSlot.rewardAmount = Mathf.Max(2, rawDet);
        }
        else
        {
            newSlot.rewardType = QuestRewardType.Cash;
            int rawCash = selected.baseRewardWeight * machineMult * 8;
            newSlot.rewardAmount = Mathf.Max(25, rawCash);
        }

        return newSlot;
    }

    private QuestData GetValidRandomQuest()
    {
        List<QuestData> valid = new List<QuestData>();
        bool dryerUnlocked = FanManager.Instance != null && FanManager.Instance.IsDryerRoomUnlocked;
        bool ironUnlocked = IronManager.Instance != null && IronManager.Instance.IsRoomUnlocked;
        bool packUnlocked = PackagingManager.Instance != null && PackagingManager.Instance.IsUnlocked;
        bool truckUnlocked = CargoTruckManager.Instance != null && CargoTruckManager.Instance.IsPurchased;

        for (int i = 0; i < dynamicQuestPool.Count; i++)
        {
            QuestData q = dynamicQuestPool[i];
            if (q == null || q.isTutorialQuest) continue;

            bool alreadyActive = false;
            for (int s = 0; s < _activeSlots.Count; s++)
            {
                if (_activeSlots[s] != null && _activeSlots[s].quest == q)
                {
                    alreadyActive = true;
                    break;
                }
            }
            if (alreadyActive) continue;

            if (q.requiredRoomStage == 1 && !dryerUnlocked) continue;
            if (q.requiredRoomStage == 2 && !ironUnlocked) continue;
            if (q.requiredRoomStage == 3 && !packUnlocked) continue;
            if (q.requiredRoomStage == 4 && !truckUnlocked) continue;

            valid.Add(q);
        }

        if (valid.Count == 0) return null;
        return valid[UnityEngine.Random.Range(0, valid.Count)];
    }

    // --- KAYIT ---

    private void SaveSlot(int index)
    {
        if (index < 0 || index >= _activeSlots.Count) return;
        var slot = _activeSlots[index];

        PlayerPrefs.SetString($"QuestSlot_{index}_ID", slot != null && slot.quest != null ? slot.quest.questID : "");
        PlayerPrefs.SetInt($"QuestSlot_{index}_Prog", slot != null ? slot.currentProgress : 0);
        PlayerPrefs.SetInt($"QuestSlot_{index}_RType", slot != null ? (int)slot.rewardType : 0);
        PlayerPrefs.SetInt($"QuestSlot_{index}_RAmt", slot != null ? slot.rewardAmount : 0);
        PlayerPrefs.SetInt($"QuestSlot_{index}_Steam", slot != null && slot.steamNotified ? 1 : 0);
        PlayerPrefs.Save();
    }

    private void LoadAllSlots()
    {
        _tutorialIndex = PlayerPrefs.GetInt(TUTORIAL_INDEX_KEY, 0);
        _activeSlots.Clear();

        for (int i = 0; i < activeSlotCount; i++)
        {
            string id = PlayerPrefs.GetString($"QuestSlot_{i}_ID", "");
            if (string.IsNullOrEmpty(id)) continue;

            QuestData found = tutorialQuests.Find(q => q != null && q.questID == id);
            if (found == null) found = dynamicQuestPool.Find(q => q != null && q.questID == id);

            if (found != null)
            {
                _activeSlots.Add(new ActiveQuestSlot
                {
                    quest = found,
                    currentProgress = PlayerPrefs.GetInt($"QuestSlot_{i}_Prog", 0),
                    rewardType = (QuestRewardType)PlayerPrefs.GetInt($"QuestSlot_{i}_RType", 0),
                    rewardAmount = PlayerPrefs.GetInt($"QuestSlot_{i}_RAmt", 50),
                    steamNotified = PlayerPrefs.GetInt($"QuestSlot_{i}_Steam", 0) == 1
                });
            }
        }
    }
}