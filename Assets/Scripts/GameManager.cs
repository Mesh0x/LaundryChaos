using System;
using UnityEngine;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    public Texture2D cursorTexture;

    [Header("Economy & Stats")]
    [SerializeField] private int currentCash = 150;
    [SerializeField] private int currentDetergent = 0; 
    [SerializeField] private int totalLaundriesWashed = 0;
    [SerializeField] private int totalLaundriesCollected = 0; 
    [SerializeField] private int totalEarnedCash = 0;          
    [SerializeField] private float totalPlayTime = 0f;        
    [SerializeField] private int activeLaundryCount = 0; 

    [Header("Ground Laundry Limit Settings")]
    [SerializeField] private int currentGroundLaundryCount = 0; 
    [SerializeField] private int maxGroundLaundryLimit = 10;    

    public int CurrentCash => currentCash;
    public int CurrentDetergent => currentDetergent;
    public int TotalLaundriesWashed => totalLaundriesWashed;
    public int TotalLaundriesCollected => totalLaundriesCollected;
    public int TotalEarnedCash => totalEarnedCash;
    public float TotalPlayTime => totalPlayTime;
    public int ActiveLaundryCount => activeLaundryCount;
    
    public bool IsGroundFull => currentGroundLaundryCount >= GetFinalMaxGroundLimit();
    public int CurrentGroundLaundryCount => currentGroundLaundryCount;
    public int MaxGroundLaundryLimit => maxGroundLaundryLimit;

    public static event Action<int> OnCashChanged;
    public static event Action<int> OnDetergentChanged; 
    public static event Action<int> OnActiveLaundryCountChanged;
    public static event Action<int, int> OnGroundLaundryCountChanged;
    public static event Action<int> OnTotalCollectedChanged; 

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            LoadData(); 
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return; 
        }
    }

    private void Update()
    {
        totalPlayTime += Time.deltaTime;

#if UNITY_EDITOR
        if (Input.GetKeyDown(KeyCode.Backspace))
        {
            AddCheatResources();
        }
#endif
    }

#if UNITY_EDITOR
    [ContextMenu("Hile: Para ve Deterjanı Maksimum Yap")]
    private void AddCheatResources()
    {
        currentCash = int.MaxValue;
        currentDetergent = int.MaxValue;
        totalEarnedCash = int.MaxValue;

        OnCashChanged?.Invoke(currentCash);
        OnDetergentChanged?.Invoke(currentDetergent);
        SaveData();

        Debug.Log("<color=green>[CHEAT]</color> Para ve Deterjan maksimum sınıra (int.MaxValue) ayarlandı!");
    }
#endif

    public void AddDetergent(int amount)
    {
        currentDetergent += amount;
        OnDetergentChanged?.Invoke(currentDetergent);
        SaveData();
    }

    public bool SpendDetergent(int amount)
    {
        if (currentDetergent < amount)
        {
            return false;
        }

        currentDetergent -= amount;
        OnDetergentChanged?.Invoke(currentDetergent);
        QuestManager.Instance?.NotifyProgress(QuestObjectiveType.SpendDetergent, amount);
        SaveData();
        return true;
    }

    public void RegisterCollectedLaundry()
    {
        totalLaundriesCollected++;
        OnTotalCollectedChanged?.Invoke(totalLaundriesCollected);
        QuestManager.Instance?.NotifyProgress(QuestObjectiveType.CollectLaundryFromGround, 1);
        SaveData();
    }

    public void RegisterWashedLaundryStats()
    {
        totalLaundriesWashed++;
        QuestManager.Instance?.NotifyProgress(QuestObjectiveType.WashLaundries, 1);
        SaveData();
    }

    public void AddLaundryCounter(int laundry)
    {
        activeLaundryCount += laundry;
        OnActiveLaundryCountChanged?.Invoke(activeLaundryCount);
    }

    public void AddCashOnly(int amount)
    {
        if (amount <= 0) return;

        currentCash += amount;
        totalEarnedCash += amount;
        OnCashChanged?.Invoke(currentCash);
        QuestManager.Instance?.NotifyProgress(QuestObjectiveType.EarnCash, amount);
        SaveData();
    }

    public void DecreaseLaundryCounter(int laundry)
    {
        activeLaundryCount = Mathf.Max(0, activeLaundryCount - laundry);
        OnActiveLaundryCountChanged?.Invoke(activeLaundryCount);
    }

    public int GetFinalMaxGroundLimit()
    {
        float bonusLimit = 0f;

        if (SkillTreeManager.Instance != null)
        {
            bonusLimit += SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.MaxGroundLimit);
        }
        else if (SkillTreeGraphBuilder1.Instance != null)
        {
            bonusLimit += SkillTreeGraphBuilder1.Instance.GetTotalCalculatedEffectValue(SkillData.SkillEffectType.MaxGroundLimit);
        }

        if (RandomUpgrade.Instance != null)
        {
            bonusLimit += RandomUpgrade.Instance.GetTotalEffectValue(SkillData.SkillEffectType.MaxGroundLimit);
        }
            
        return maxGroundLaundryLimit + Mathf.RoundToInt(bonusLimit);
    }

    public void IncreaseGroundLaundry() 
    { 
        currentGroundLaundryCount++; 
        OnGroundLaundryCountChanged?.Invoke(currentGroundLaundryCount, GetFinalMaxGroundLimit()); 
    }

    public void DecreaseGroundLaundry() 
    { 
        currentGroundLaundryCount = Mathf.Max(0, currentGroundLaundryCount - 1); 
        OnGroundLaundryCountChanged?.Invoke(currentGroundLaundryCount, GetFinalMaxGroundLimit()); 
    }

    public void UpgradeGroundLimit(int extraLimit) 
    { 
        maxGroundLaundryLimit += extraLimit; 
        OnGroundLaundryCountChanged?.Invoke(currentGroundLaundryCount, GetFinalMaxGroundLimit()); 
    }

    public bool SpendCash(int amount) 
    { 
        if (currentCash < amount)
        {
            Debug.LogWarning($"[EKONOMİ] Yetersiz bakiye! Gereken: ${amount}, Mevcut: ${currentCash}");
            return false;
        }

        currentCash -= amount; 
        OnCashChanged?.Invoke(currentCash); 
        QuestManager.Instance?.NotifyProgress(QuestObjectiveType.SpendCash, amount);
        SaveData(); 
        return true;
    }

    public void SaveData() 
    { 
        PlayerPrefs.SetInt("Saved Cash", currentCash); 
        PlayerPrefs.SetInt("Saved Detergent", currentDetergent);
        PlayerPrefs.SetInt("Saved TotalEarnedCash", totalEarnedCash);
        PlayerPrefs.SetInt("Saved TotalCollected", totalLaundriesCollected);
        PlayerPrefs.SetFloat("Saved PlayTime", totalPlayTime);
        PlayerPrefs.Save(); 
    }

    public void LoadData() 
    { 
        currentCash = PlayerPrefs.GetInt("Saved Cash", 0); 
        currentDetergent = PlayerPrefs.GetInt("Saved Detergent", 0);
        totalEarnedCash = PlayerPrefs.GetInt("Saved TotalEarnedCash", 0);
        totalLaundriesCollected = PlayerPrefs.GetInt("Saved TotalCollected", 0);
        totalPlayTime = PlayerPrefs.GetFloat("Saved PlayTime", 0f);
    }

    private void OnApplicationQuit()
    {
        SaveData();
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            SaveData();
        }
    }
}