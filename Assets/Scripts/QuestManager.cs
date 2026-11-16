using System;
using System.Collections.Generic;
using UnityEngine;

public enum QuestRewardType { Cash, Detergent }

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
        public bool isLoopQuest;

        public bool IsCompleted => quest != null && currentProgress >= quest.targetAmount;
    }

    private const string KEY_COUNT = "QuestSlot_Count";
    private const string KEY_CLAIMED = "QuestClaimed_";
    private const string KEY_MIGRATED = "Quest_ClaimedMigrated";
    private const string KEY_OLD_INDEX = "Quest_GlobalIndex";
    private const int MAX_SAVED_SLOTS = 32;
    private const float SAVE_INTERVAL = 3f;

    [Header("Pano Ayarı")]
    [SerializeField] private int activeSlotCount = 4;
    [SerializeField] private int loopQuestSlotCount = 1;

    [Header("Sıralı Ana Görevler (Senaryo)")]
    [SerializeField] private List<QuestData> tutorialQuests = new List<QuestData>();
    [SerializeField] private List<QuestData> introQuests = new List<QuestData>();
    [SerializeField] private List<QuestData> midQuests = new List<QuestData>();
    [SerializeField] private List<QuestData> endQuests = new List<QuestData>();

    [Header("Sonsuz Tekrarlı Görev Havuzu")]
    [SerializeField] private List<QuestData> infiniteRepeatQuests = new List<QuestData>();

    [Header("Ödül Denge Ayarları")]
    [Range(0f, 1f)]
    [SerializeField] private float detergentRewardChance = 0.48f;

    [Header("Tutorial Ödül Ayarları (Daha Cömert Başlangıç)")]
    [SerializeField] private float tutorialCashPerWeight = 3.2f;
    [SerializeField] private float tutorialDetergentDivisor = 4.5f;
    [SerializeField] private int tutorialMinCash = 35;
    [SerializeField] private int tutorialMinDetergent = 4;

    [Header("Ana Görev Ödülleri (Intro / Mid / EndGame - Dengeli)")]
    [SerializeField] private float mainCashPerWeight = 2.6f;
    [SerializeField] private float mainDetergentDivisor = 5.2f;
    [SerializeField] private float mainDetergentGrowthPerQuest = 0.05f;
    [SerializeField] private int mainMinCash = 45;
    [SerializeField] private int mainMinDetergent = 4;

    [Header("Loop Görev Ödülleri (Dengeli + Hedefe Duyarlı)")]
    [SerializeField] private float loopCashPerWeight = 2.8f;
    [SerializeField] private float loopDetergentDivisor = 3.4f;
    [SerializeField] private int loopMinCash = 50;
    [SerializeField] private int loopMinDetergent = 6;
    [SerializeField] private int loopMinTarget = 5;

    private readonly List<ActiveQuestSlot> _activeSlots = new List<ActiveQuestSlot>();
    private readonly HashSet<string> _claimedMainIds = new HashSet<string>();
    private List<QuestData> _allMainQuestsCache;

    private int _lastSavedCount;
    private bool _dirty;
    private float _saveTimer;

    public IReadOnlyList<ActiveQuestSlot> ActiveSlots => _activeSlots;

    public static event Action OnQuestSlotsUpdated;
    public static event Action<ActiveQuestSlot> OnQuestCompleted;

    private List<QuestData> AllMainQuests
    {
        get
        {
            if (_allMainQuestsCache == null)
            {
                _allMainQuestsCache = new List<QuestData>();
                if (tutorialQuests != null) _allMainQuestsCache.AddRange(tutorialQuests);
                if (introQuests != null) _allMainQuestsCache.AddRange(introQuests);
                if (midQuests != null) _allMainQuestsCache.AddRange(midQuests);
                if (endQuests != null) _allMainQuestsCache.AddRange(endQuests);
                _allMainQuestsCache.RemoveAll(q => q == null);
            }
            return _allMainQuestsCache;
        }
    }

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        SanitizeLists();
        LoadClaimed();
        LoadAllSlots();
        MigrateOldProgressIfNeeded();
    }

    private void Start()
    {
        if (Instance != this) return;

        FillEmptySlots();
        SaveAllSlots();
        FlushSave();
        OnQuestSlotsUpdated?.Invoke();
    }

    private void Update()
    {
        if (!_dirty) return;
        _saveTimer += Time.unscaledDeltaTime;
        if (_saveTimer >= SAVE_INTERVAL) FlushSave();
    }

    private void OnApplicationPause(bool pause) { if (pause && Instance == this) FlushSave(); }
    private void OnApplicationFocus(bool focus) { if (!focus && Instance == this) FlushSave(); }
    private void OnApplicationQuit() { if (Instance == this) FlushSave(); }

    private void OnDestroy()
    {
        if (Instance != this) return;
        FlushSave();
        ClearAllSlots();
        Instance = null;
    }

    private void FlushSave()
    {
        PlayerPrefs.Save();
        _dirty = false;
        _saveTimer = 0f;
    }

    private void SanitizeLists()
    {
        if (tutorialQuests == null) tutorialQuests = new List<QuestData>();
        if (introQuests == null) introQuests = new List<QuestData>();
        if (midQuests == null) midQuests = new List<QuestData>();
        if (endQuests == null) endQuests = new List<QuestData>();
        if (infiniteRepeatQuests == null) infiniteRepeatQuests = new List<QuestData>();

        tutorialQuests.RemoveAll(q => q == null);
        introQuests.RemoveAll(q => q == null);
        midQuests.RemoveAll(q => q == null);
        endQuests.RemoveAll(q => q == null);
        infiniteRepeatQuests.RemoveAll(q => q == null);

        var seen = new HashSet<string>();
        foreach (var q in AllMainQuests)
        {
            if (string.IsNullOrEmpty(q.questID))
                Debug.LogWarning($"[QuestManager] '{q.name}' görevinin questID'si boş!", q);
            else if (!seen.Add(q.questID))
                Debug.LogWarning($"[QuestManager] Aynı questID birden fazla ana görevde var: {q.questID}", q);
        }
    }

    public void NotifyProgress(QuestObjectiveType type, int amount = 1)
    {
        if (amount <= 0) return;

        string statKey = $"QuestStat_Total_{type}";
        PlayerPrefs.SetInt(statKey, PlayerPrefs.GetInt(statKey, 0) + amount);
        _dirty = true;

        if (type == QuestObjectiveType.UnlockSpecificSkill)
        {
            return;
        }

        bool changed = false;
        List<ActiveQuestSlot> newlyCompleted = null;

        for (int i = 0; i < _activeSlots.Count; i++)
        {
            var slot = _activeSlots[i];
            if (slot == null || slot.quest == null || slot.IsCompleted) continue;
            if (slot.quest.objectiveType != type) continue;

            int target = slot.quest.targetAmount;
            int newProgress;

            if (slot.isLoopQuest)
            {
                newProgress = Mathf.Min(slot.currentProgress + amount, target);
            }
            else
            {
                newProgress = Mathf.Min(Mathf.Max(slot.currentProgress, GetRetroactiveProgress(slot.quest)), target);
            }

            if (newProgress == slot.currentProgress) continue;

            slot.currentProgress = newProgress;
            changed = true;

            if (slot.IsCompleted && !slot.steamNotified)
            {
                slot.steamNotified = true;
                if (newlyCompleted == null) newlyCompleted = new List<ActiveQuestSlot>();
                newlyCompleted.Add(slot);
            }
        }

        if (!changed) return;

        FinalizeCompletions(newlyCompleted);
        SaveAllSlots();
        OnQuestSlotsUpdated?.Invoke();
    }

    public void NotifySpecificSkillUnlocked(SkillData.SkillEffectType skillEffect)
    {
        bool changed = false;
        List<ActiveQuestSlot> newlyCompleted = null;

        for (int i = 0; i < _activeSlots.Count; i++)
        {
            var slot = _activeSlots[i];
            if (slot == null || slot.quest == null || slot.IsCompleted) continue;

            if (slot.quest.objectiveType == QuestObjectiveType.UnlockSpecificSkill &&
                slot.quest.targetSkillEffect == skillEffect)
            {
                slot.currentProgress = slot.quest.targetAmount;
                changed = true;

                if (!slot.steamNotified)
                {
                    slot.steamNotified = true;
                    if (newlyCompleted == null) newlyCompleted = new List<ActiveQuestSlot>();
                    newlyCompleted.Add(slot);
                }
            }
        }

        if (!changed) return;

        FinalizeCompletions(newlyCompleted);
        SaveAllSlots();
        OnQuestSlotsUpdated?.Invoke();
    }

    private void FinalizeCompletions(List<ActiveQuestSlot> newlyCompleted)
    {
        if (newlyCompleted == null) return;

        for (int k = newlyCompleted.Count - 1; k >= 0; k--)
        {
            int idx = _activeSlots.IndexOf(newlyCompleted[k]);
            MoveSlotToTop(idx);
        }

        for (int k = 0; k < newlyCompleted.Count; k++)
        {
            OnQuestCompleted?.Invoke(newlyCompleted[k]);
        }
    }

    private void MoveSlotToTop(int index)
    {
        if (index <= 0 || index >= _activeSlots.Count) return;
        var slot = _activeSlots[index];
        _activeSlots.RemoveAt(index);
        _activeSlots.Insert(0, slot);
    }

    public bool TryClaimSlot(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= _activeSlots.Count) return false;
        var slot = _activeSlots[slotIndex];
        if (slot == null || !slot.IsCompleted) return false;

        slot.steamNotified = true;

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

        if (!slot.isLoopQuest && slot.quest != null)
        {
            MarkClaimed(slot.quest.questID);
        }

        _activeSlots.RemoveAt(slotIndex);

        ActiveQuestSlot nextSlot = CreateNextQuestSlot();
        if (nextSlot != null) AddNewSlot(nextSlot);

        SaveAllSlots();
        FlushSave();
        OnQuestSlotsUpdated?.Invoke();

        DestroyQuestClone(slot);
        return true;
    }

    private void FillEmptySlots()
    {
        int safety = activeSlotCount + 10;

        while (_activeSlots.Count < activeSlotCount && safety-- > 0)
        {
            ActiveQuestSlot newSlot = CreateNextQuestSlot();
            if (newSlot == null) break;
            AddNewSlot(newSlot);
        }
    }

    private void AddNewSlot(ActiveQuestSlot slot)
    {
        if (slot.IsCompleted)
        {
            slot.steamNotified = true;
            _activeSlots.Insert(0, slot);
            OnQuestCompleted?.Invoke(slot);
        }
        else
        {
            _activeSlots.Add(slot);
        }
    }

    private int GetRemainingTutorialCount()
    {
        int remaining = 0;
        for (int i = 0; i < tutorialQuests.Count; i++)
        {
            var q = tutorialQuests[i];
            if (q != null && !_claimedMainIds.Contains(q.questID)) remaining++;
        }
        return remaining;
    }

    private ActiveQuestSlot CreateNextQuestSlot()
    {
        bool canShowLoop = GetRemainingTutorialCount() < activeSlotCount;

        int currentLoopCount = 0;
        for (int i = 0; i < _activeSlots.Count; i++)
        {
            if (_activeSlots[i] != null && _activeSlots[i].isLoopQuest) currentLoopCount++;
        }

        if (canShowLoop && currentLoopCount < loopQuestSlotCount)
        {
            ActiveQuestSlot loopSlot = GenerateLoopQuest();
            if (loopSlot != null) return loopSlot;
        }

        QuestData nextMain = PickNextMainQuest();
        if (nextMain != null) return GenerateMainQuest(nextMain);

        return GenerateLoopQuest();
    }

    private QuestData PickNextMainQuest()
    {
        var all = AllMainQuests;
        for (int i = 0; i < all.Count; i++)
        {
            QuestData q = all[i];
            if (_claimedMainIds.Contains(q.questID)) continue;
            if (IsMainQuestActive(q.questID)) continue;
            return q;
        }
        return null;
    }

    private bool IsMainQuestActive(string id)
    {
        for (int i = 0; i < _activeSlots.Count; i++)
        {
            var s = _activeSlots[i];
            if (s != null && !s.isLoopQuest && s.quest != null && s.quest.questID == id) return true;
        }
        return false;
    }

    // Hedef büyüklüğüne göre efor çarpanı: 1 -> 1.0x, 10 -> ~1.5x, 100 -> ~2.0x, 1000 -> ~2.5x
    private static float GetTargetEffortMultiplier(QuestData quest)
    {
        int target = Mathf.Max(1, quest.targetAmount);
        if (target <= 1) return 1.0f;

        if (quest.objectiveType == QuestObjectiveType.SpendCash ||
            quest.objectiveType == QuestObjectiveType.EarnCash)
        {
            return 1f + Mathf.Log10(Mathf.Max(10f, target)) * 0.30f;
        }

        return 1f + Mathf.Log10(target) * 0.50f;
    }

    private ActiveQuestSlot GenerateMainQuest(QuestData selected)
    {
        int startingProgress = Mathf.Min(GetRetroactiveProgress(selected), selected.targetAmount);

        bool giveDetergent = UnityEngine.Random.value < detergentRewardChance;
        int machineMult = WashingMachineManager.Instance != null
            ? Mathf.Max(1, WashingMachineManager.Instance.BoughtMachineCount) : 1;

        var newSlot = new ActiveQuestSlot
        {
            quest = selected,
            currentProgress = startingProgress,
            isLoopQuest = false,
            steamNotified = false
        };

        // Tutorial görevleri başlangıçta oyuncuya nefes aldırmak için daha cömert ödül verir
        if (selected.phase == QuestPhase.Tutorial)
        {
            if (giveDetergent)
            {
                newSlot.rewardType = QuestRewardType.Detergent;
                int rawDet = Mathf.RoundToInt(selected.baseRewardWeight / tutorialDetergentDivisor);
                newSlot.rewardAmount = Mathf.Max(tutorialMinDetergent, rawDet);
            }
            else
            {
                newSlot.rewardType = QuestRewardType.Cash;
                int rawCash = Mathf.RoundToInt(selected.baseRewardWeight * tutorialCashPerWeight);
                newSlot.rewardAmount = Mathf.Max(tutorialMinCash, rawCash);
            }
            return newSlot;
        }

        // Normal görevler daha düşük tabanla başlar ama hedef sayısı (10 -> 100 -> 1000) büyüdükçe ödülü katlar
        float phaseMult = selected.phase switch
        {
            QuestPhase.Intro => 0.95f,
            QuestPhase.Mid => 1.15f,
            QuestPhase.EndGame => 1.40f,
            _ => 1.0f
        };

        float effortMult = GetTargetEffortMultiplier(selected);

        if (giveDetergent)
        {
            newSlot.rewardType = QuestRewardType.Detergent;
            float growth = 1f + (_claimedMainIds.Count * mainDetergentGrowthPerQuest);
            int rawDet = Mathf.RoundToInt((selected.baseRewardWeight / mainDetergentDivisor) * phaseMult * effortMult * growth);
            newSlot.rewardAmount = Mathf.Max(mainMinDetergent, rawDet);
        }
        else
        {
            newSlot.rewardType = QuestRewardType.Cash;
            int rawCash = Mathf.RoundToInt(selected.baseRewardWeight * machineMult * mainCashPerWeight * phaseMult * effortMult);
            newSlot.rewardAmount = Mathf.Max(mainMinCash, rawCash);
        }

        return newSlot;
    }

    private bool IsLoopEligible(QuestData q)
    {
        if (q == null) return false;

        if (q.objectiveType == QuestObjectiveType.UnlockSpecificSkill ||
            q.objectiveType == QuestObjectiveType.UnlockRoom ||
            q.objectiveType == QuestObjectiveType.UnlockAnySkillCount ||
            q.objectiveType == QuestObjectiveType.MaxAllSkills ||
            q.objectiveType == QuestObjectiveType.UnlockAllLaundries)
            return false;

        for (int s = 0; s < _activeSlots.Count; s++)
        {
            var slot = _activeSlots[s];
            if (slot != null && slot.quest != null && slot.quest.objectiveType == q.objectiveType)
                return false;
        }

        if (q.objectiveType == QuestObjectiveType.DeliverPackages &&
            (CargoTruckManager.Instance == null || !CargoTruckManager.Instance.IsPurchased))
            return false;

        if (q.objectiveType == QuestObjectiveType.PackBoxes &&
            (PackagingManager.Instance == null || !PackagingManager.Instance.IsUnlocked))
            return false;

        if (q.objectiveType == QuestObjectiveType.IronLaundries &&
            (IronManager.Instance == null || !IronManager.Instance.IsRoomUnlocked))
            return false;

        if (q.objectiveType == QuestObjectiveType.DryLaundries &&
            (FanManager.Instance == null || !FanManager.Instance.IsDryerRoomUnlocked))
            return false;

        return true;
    }

    private ActiveQuestSlot GenerateLoopQuest()
    {
        if (infiniteRepeatQuests.Count == 0) return null;

        var eligible = new List<QuestData>();
        for (int i = 0; i < infiniteRepeatQuests.Count; i++)
        {
            if (IsLoopEligible(infiniteRepeatQuests[i])) eligible.Add(infiniteRepeatQuests[i]);
        }

        if (eligible.Count == 0) return null;

        QuestData baseQuest = eligible[UnityEngine.Random.Range(0, eligible.Count)];
        QuestData clonedQuest = Instantiate(baseQuest);
        clonedQuest.name = baseQuest.name + " (Loop)";

        int stage = 1;
        bool dryer = FanManager.Instance != null && FanManager.Instance.IsDryerRoomUnlocked;
        bool iron = IronManager.Instance != null && IronManager.Instance.IsRoomUnlocked;
        bool late = (PackagingManager.Instance != null && PackagingManager.Instance.IsUnlocked) ||
                    (CargoTruckManager.Instance != null && CargoTruckManager.Instance.IsPurchased);

        if (dryer)
        {
            stage = 2;
            if (iron)
            {
                stage = 3;
                if (late) stage = 4;
            }
        }

        float stageScale = stage switch
        {
            1 => UnityEngine.Random.Range(0.25f, 0.50f),
            2 => UnityEngine.Random.Range(1.0f, 1.8f),
            3 => UnityEngine.Random.Range(2.5f, 4.0f),
            _ => UnityEngine.Random.Range(5.0f, 8.0f)
        };

        clonedQuest.targetAmount = Mathf.Max(loopMinTarget, Mathf.RoundToInt(baseQuest.targetAmount * stageScale));

        bool giveDetergent = UnityEngine.Random.value < detergentRewardChance;

        var newSlot = new ActiveQuestSlot
        {
            quest = clonedQuest,
            currentProgress = 0,
            isLoopQuest = true,
            steamNotified = false
        };

        // Loop görevlerde hem odaya hem de hedef sayısının büyüklüğüne göre dengeli ödül
        float rewardScale = Mathf.Max(0.75f, stageScale * 0.70f) * GetTargetEffortMultiplier(clonedQuest) * 0.65f;

        if (giveDetergent)
        {
            newSlot.rewardType = QuestRewardType.Detergent;
            newSlot.rewardAmount = Mathf.Max(loopMinDetergent,
                Mathf.RoundToInt((clonedQuest.baseRewardWeight / loopDetergentDivisor) * rewardScale));
        }
        else
        {
            newSlot.rewardType = QuestRewardType.Cash;
            newSlot.rewardAmount = Mathf.Max(loopMinCash,
                Mathf.RoundToInt(clonedQuest.baseRewardWeight * loopCashPerWeight * rewardScale));
        }

        return newSlot;
    }

    private int GetRetroactiveProgress(QuestData quest)
    {
        if (quest.objectiveType == QuestObjectiveType.HireWorker)
        {
            if (CharacterManager.Instance != null)
            {
                var dict = CharacterManager.Instance.GetAllCharacterCounts();
                int totalWorkers = 0;
                foreach (var v in dict.Values) totalWorkers += v;
                return totalWorkers;
            }
        }
        else if (quest.objectiveType == QuestObjectiveType.HireGirl)
        {
            if (CharacterManager.Instance != null) return CharacterManager.Instance.GetBoughtCount("Girl");
        }
        else if (quest.objectiveType == QuestObjectiveType.HireBaby)
        {
            if (CharacterManager.Instance != null) return CharacterManager.Instance.GetBoughtCount("Baby");
        }
        else if (quest.objectiveType == QuestObjectiveType.HireTiger)
        {
            if (CharacterManager.Instance != null) return CharacterManager.Instance.GetBoughtCount("Tiger");
        }
        else if (quest.objectiveType == QuestObjectiveType.BuyAircraft)
        {
            if (CharacterManager.Instance != null) return CharacterManager.Instance.GetBoughtCount("AirCraft");
        }
        else if (quest.objectiveType == QuestObjectiveType.EarnCash)
        {
            int statEarned = PlayerPrefs.GetInt($"QuestStat_Total_{QuestObjectiveType.EarnCash}", 0);
            int totalEarned = GameManager.Instance != null ? GameManager.Instance.TotalEarnedCash : 0;
            return Mathf.Max(statEarned, totalEarned);
        }
        else if (quest.objectiveType == QuestObjectiveType.UnlockAnySkillCount)
        {
            return PlayerPrefs.GetInt($"QuestStat_Total_{QuestObjectiveType.UnlockAnySkillCount}", 0);
        }
        else if (quest.objectiveType == QuestObjectiveType.UnlockSpecificSkill)
        {
            if (SkillTreeManager.Instance != null)
                return SkillTreeManager.Instance.GetLevelByEffectType(quest.targetSkillEffect) > 0 ? 1 : 0;
            else if (SkillTreeGraphBuilder1.Instance != null)
                return SkillTreeGraphBuilder1.Instance.GetLevelByEffectType(quest.targetSkillEffect) > 0 ? 1 : 0;
            return 0;
        }
        else if (quest.objectiveType == QuestObjectiveType.UnlockRoom)
        {
            int unlockedRooms = 0;
            if (FanManager.Instance != null && FanManager.Instance.IsDryerRoomUnlocked) unlockedRooms++;
            if (IronManager.Instance != null && IronManager.Instance.IsRoomUnlocked) unlockedRooms++;
            if (PackagingManager.Instance != null && PackagingManager.Instance.IsUnlocked) unlockedRooms++;
            if (CargoTruckManager.Instance != null && CargoTruckManager.Instance.IsPurchased) unlockedRooms++;
            return unlockedRooms;
        }

        return PlayerPrefs.GetInt($"QuestStat_Total_{quest.objectiveType}", 0);
    }

    private void LoadClaimed()
    {
        _claimedMainIds.Clear();
        var all = AllMainQuests;
        for (int i = 0; i < all.Count; i++)
        {
            string id = all[i].questID;
            if (string.IsNullOrEmpty(id)) continue;
            if (PlayerPrefs.GetInt(KEY_CLAIMED + id, 0) == 1) _claimedMainIds.Add(id);
        }
    }

    private void MarkClaimed(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        _claimedMainIds.Add(id);
        PlayerPrefs.SetInt(KEY_CLAIMED + id, 1);
        _dirty = true;
    }

    private void MigrateOldProgressIfNeeded()
    {
        if (PlayerPrefs.GetInt(KEY_MIGRATED, 0) == 1) return;

        if (PlayerPrefs.HasKey(KEY_OLD_INDEX))
        {
            int oldIndex = PlayerPrefs.GetInt(KEY_OLD_INDEX, 0);
            var all = AllMainQuests;
            int limit = Mathf.Min(oldIndex, all.Count);

            for (int i = 0; i < limit; i++)
            {
                if (!IsMainQuestActive(all[i].questID)) MarkClaimed(all[i].questID);
            }
            PlayerPrefs.DeleteKey(KEY_OLD_INDEX);
        }

        PlayerPrefs.SetInt(KEY_MIGRATED, 1);
        _dirty = true;
    }

    private void SaveSlot(int index)
    {
        if (index < 0 || index >= _activeSlots.Count) return;
        var slot = _activeSlots[index];

        PlayerPrefs.SetString($"QuestSlot_{index}_ID", slot != null && slot.quest != null ? slot.quest.questID : "");
        PlayerPrefs.SetInt($"QuestSlot_{index}_Prog", slot != null ? slot.currentProgress : 0);
        PlayerPrefs.SetInt($"QuestSlot_{index}_RType", slot != null ? (int)slot.rewardType : 0);
        PlayerPrefs.SetInt($"QuestSlot_{index}_RAmt", slot != null ? slot.rewardAmount : 0);
        PlayerPrefs.SetInt($"QuestSlot_{index}_Steam", slot != null && slot.steamNotified ? 1 : 0);
        PlayerPrefs.SetInt($"QuestSlot_{index}_IsLoop", slot != null && slot.isLoopQuest ? 1 : 0);
        PlayerPrefs.SetInt($"QuestSlot_{index}_TargetAmt", slot != null && slot.quest != null ? slot.quest.targetAmount : 0);
    }

    private void ClearSlotKeys(int index)
    {
        PlayerPrefs.DeleteKey($"QuestSlot_{index}_ID");
        PlayerPrefs.DeleteKey($"QuestSlot_{index}_Prog");
        PlayerPrefs.DeleteKey($"QuestSlot_{index}_RType");
        PlayerPrefs.DeleteKey($"QuestSlot_{index}_RAmt");
        PlayerPrefs.DeleteKey($"QuestSlot_{index}_Steam");
        PlayerPrefs.DeleteKey($"QuestSlot_{index}_IsLoop");
        PlayerPrefs.DeleteKey($"QuestSlot_{index}_TargetAmt");
    }

    private void SaveAllSlots()
    {
        for (int i = 0; i < _activeSlots.Count; i++) SaveSlot(i);

        for (int i = _activeSlots.Count; i < _lastSavedCount; i++) ClearSlotKeys(i);

        PlayerPrefs.SetInt(KEY_COUNT, _activeSlots.Count);
        _lastSavedCount = _activeSlots.Count;
        _dirty = true;
    }

    private void LoadAllSlots()
    {
        ClearAllSlots();

        int savedCount = Mathf.Clamp(PlayerPrefs.GetInt(KEY_COUNT, activeSlotCount), 0, MAX_SAVED_SLOTS);
        _lastSavedCount = savedCount;
        bool needsResave = false;

        for (int i = 0; i < savedCount; i++)
        {
            string id = PlayerPrefs.GetString($"QuestSlot_{i}_ID", "");
            if (string.IsNullOrEmpty(id)) { needsResave = true; continue; }

            bool isLoop = PlayerPrefs.GetInt($"QuestSlot_{i}_IsLoop", 0) == 1;
            QuestData foundOriginal = FindQuest(id, isLoop);

            if (foundOriginal == null || (!isLoop && _claimedMainIds.Contains(id)))
            {
                needsResave = true;
                continue;
            }

            QuestData slotQuest = foundOriginal;
            if (isLoop)
            {
                int savedTarget = PlayerPrefs.GetInt($"QuestSlot_{i}_TargetAmt", foundOriginal.targetAmount);
                slotQuest = Instantiate(foundOriginal);
                slotQuest.name = foundOriginal.name + " (Loop)";
                slotQuest.targetAmount = savedTarget;
            }

            _activeSlots.Add(new ActiveQuestSlot
            {
                quest = slotQuest,
                currentProgress = PlayerPrefs.GetInt($"QuestSlot_{i}_Prog", 0),
                rewardType = (QuestRewardType)PlayerPrefs.GetInt($"QuestSlot_{i}_RType", 0),
                rewardAmount = PlayerPrefs.GetInt($"QuestSlot_{i}_RAmt", 50),
                steamNotified = PlayerPrefs.GetInt($"QuestSlot_{i}_Steam", 0) == 1,
                isLoopQuest = isLoop
            });
        }

        if (needsResave || _activeSlots.Count != savedCount) SaveAllSlots();
    }

    private QuestData FindQuest(string id, bool isLoop)
    {
        if (isLoop) return FindInList(infiniteRepeatQuests, id);

        QuestData q = FindInList(tutorialQuests, id);
        if (q != null) return q;
        q = FindInList(introQuests, id);
        if (q != null) return q;
        q = FindInList(midQuests, id);
        if (q != null) return q;
        return FindInList(endQuests, id);
    }

    private static QuestData FindInList(List<QuestData> list, string id)
    {
        if (list == null) return null;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null && list[i].questID == id) return list[i];
        }
        return null;
    }

    private static void DestroyQuestClone(ActiveQuestSlot slot)
    {
        if (slot != null && slot.isLoopQuest && slot.quest != null)
        {
            Destroy(slot.quest);
        }
    }

    private void ClearAllSlots()
    {
        for (int i = 0; i < _activeSlots.Count; i++) DestroyQuestClone(_activeSlots[i]);
        _activeSlots.Clear();
    }

    [ContextMenu("Test: Panoyu ve Görev Sırasını Sıfırla")]
    public void ResetAllQuestsDebug()
    {
        foreach (var q in AllMainQuests)
        {
            if (!string.IsNullOrEmpty(q.questID)) PlayerPrefs.DeleteKey(KEY_CLAIMED + q.questID);
        }

        for (int i = 0; i < MAX_SAVED_SLOTS; i++) ClearSlotKeys(i);

        PlayerPrefs.DeleteKey(KEY_COUNT);
        PlayerPrefs.DeleteKey(KEY_OLD_INDEX);
        PlayerPrefs.DeleteKey(KEY_MIGRATED);

        foreach (QuestObjectiveType type in Enum.GetValues(typeof(QuestObjectiveType)))
        {
            PlayerPrefs.DeleteKey($"QuestStat_Total_{type}");
        }
        PlayerPrefs.Save();

        _claimedMainIds.Clear();
        _lastSavedCount = 0;

        if (!Application.isPlaying)
        {
            Debug.Log("<color=cyan>Görev verileri sıfırlandı.</color>");
            return;
        }

        ClearAllSlots();
        PlayerPrefs.SetInt(KEY_MIGRATED, 1);
        FillEmptySlots();
        SaveAllSlots();
        FlushSave();
        OnQuestSlotsUpdated?.Invoke();

        Debug.Log("<color=cyan>Tüm görev verileri sıfırlandı ve pano yeniden dolduruldu.</color>");
    }
}