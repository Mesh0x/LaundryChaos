using System;
using System.Collections.Generic;
using UnityEngine;

public class BotManager : MonoBehaviour
{
    public static BotManager Instance { get; private set; }

    [Header("Oda Kimliği")]
    [Tooltip("Farklı odalarda farklı bot yöneticileri için (0, 1, 2...)")]
    [SerializeField] private int roomId = 0;

    [Header("Prefab ve Doğma Noktaları")]
    [SerializeField] private GameObject botPrefab;
    [SerializeField] private Transform[] spawnPoints;

    [Header("Kilit Koşulu (Collected Şartı)")]
    [Tooltip("Bu odadaki botların açılması için toplanması gereken toplam çamaşır sayısı")]
    [SerializeField] private int requiredTotalCollected = 30;

    [Header("Hız Dengesi (İlk 5 Seviye)")]
    [SerializeField] private float baseSpeed = 3.0f;
    [SerializeField] private float speedIncreasePerLevel = 0.75f;

    [Header("Fiyatlandırma")]
    [SerializeField] private int baseSpeedUpgradeCost = 75;
    [SerializeField] private float speedCostMultiplier = 1.35f;

    [SerializeField] private int baseNewBotCost = 350;
    [SerializeField] private float newBotCostMultiplier = 1.55f;

    private const int MaxSpeedLevel = 5;
    private const int MaxBotCount = 10;

    private string SpeedLevelKey => $"Bot_Room_{roomId}_Speed_Level";
    private string BotCountKey => $"Bot_Room_{roomId}_Active_Count";

    private int _speedLevel = 0;
    private int _botCount = 1;

    private readonly List<GameObject> _activeBots = new();

    public int SpeedLevel => _speedLevel;
    public int BotCount => _botCount;
    public int RequiredCollected => requiredTotalCollected;
    public bool IsUnlocked => GameManager.Instance == null || GameManager.Instance.TotalLaundriesCollected >= requiredTotalCollected;
    public bool IsMaxedOut => _speedLevel >= MaxSpeedLevel && _botCount >= MaxBotCount;
    public bool IsUpgradingSpeed => _speedLevel < MaxSpeedLevel;

    public float CurrentMoveSpeed => baseSpeed + (_speedLevel * speedIncreasePerLevel);

    public static event Action<int, string, bool> OnBotUpgradeStateChanged;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else { Destroy(gameObject); return; }

        LoadData();
    }

    private void Start()
    {
        SpawnInitialBots();
        TriggerStateUpdate();
    }

    private void OnEnable()
    {
        GameManager.OnTotalCollectedChanged += HandleCollectedCountChanged;
    }

    private void OnDisable()
    {
        GameManager.OnTotalCollectedChanged -= HandleCollectedCountChanged;
    }

    private void HandleCollectedCountChanged(int totalCollected)
    {
        TriggerStateUpdate();
    }

    private void LoadData()
    {
        _speedLevel = PlayerPrefs.GetInt(SpeedLevelKey, 0);
        _botCount = PlayerPrefs.GetInt(BotCountKey, 1);
    }

    private void SpawnInitialBots()
    {
        for (int i = 0; i < _botCount; i++)
        {
            SpawnBotInstance(i, playBuildAnim: false);
        }
    }

    private void SpawnBotInstance(int index, bool playBuildAnim)
    {
        if (botPrefab == null) return;

        Vector3 spawnPos = transform.position;
        Transform idleTransform = null;

        if (spawnPoints != null && spawnPoints.Length > index && spawnPoints[index] != null)
        {
            spawnPos = spawnPoints[index].position;
            idleTransform = spawnPoints[index];
        }

        GameObject botObj = Instantiate(botPrefab, spawnPos, Quaternion.identity);
        if (idleTransform != null && botObj.TryGetComponent<LaundryBot>(out var botScript))
        {
            botScript.SetIdlePoint(idleTransform);
        }

        if (botObj.TryGetComponent<MachineBuildSequence>(out var buildSeq))
        {
            if (playBuildAnim) buildSeq.PlayBuildAnimation();
            else buildSeq.ShowInstant();
        }

        _activeBots.Add(botObj);
    }

    public int GetCurrentCost()
    {
        if (IsMaxedOut) return 0;

        if (IsUpgradingSpeed)
        {
            return Mathf.RoundToInt(baseSpeedUpgradeCost * Mathf.Pow(speedCostMultiplier, _speedLevel));
        }
        else
        {
            int extraBotIndex = _botCount - 1;
            return Mathf.RoundToInt(baseNewBotCost * Mathf.Pow(newBotCostMultiplier, extraBotIndex));
        }
    }

    public string GetButtonDisplayText()
    {
        if (!IsUnlocked)
        {
            int current = GameManager.Instance != null ? GameManager.Instance.TotalLaundriesCollected : 0;
            return $"Lock\n({current}/{requiredTotalCollected})";
        }

        if (IsMaxedOut) return "MAX BOTS";

        if (IsUpgradingSpeed)
        {
            return $"Spd {_speedLevel + 1}/{MaxSpeedLevel}\n${GetCurrentCost()}";
        }
        else
        {
            return $"Add Bot ({_botCount + 1}/{MaxBotCount})\n${GetCurrentCost()}";
        }
    }

    public bool BuyUpgrade()
    {
        if (!IsUnlocked || IsMaxedOut || GameManager.Instance == null) return false;

        int cost = GetCurrentCost();
        if (GameManager.Instance.SpendCash(cost))
        {
            if (IsUpgradingSpeed)
            {
                _speedLevel++;
                PlayerPrefs.SetInt(SpeedLevelKey, _speedLevel);
            }
            else
            {
                _botCount++;
                QuestManager.Instance?.NotifyProgress(QuestObjectiveType.BuyAutoBot, 1);
                PlayerPrefs.SetInt(BotCountKey, _botCount);
                SpawnBotInstance(_botCount - 1, playBuildAnim: true);
            }

            PlayerPrefs.Save();
            TriggerStateUpdate();
            return true;
        }

        return false;
    }

    public void TriggerStateUpdate()
    {
        bool interactable = IsUnlocked && !IsMaxedOut;
        OnBotUpgradeStateChanged?.Invoke(GetCurrentCost(), GetButtonDisplayText(), interactable);
    }
}