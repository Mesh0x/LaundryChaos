using System;
using UnityEngine;

public class DetergentManager : MonoBehaviour
{
    public static DetergentManager Instance { get; private set; }

    [Header("Maliyet Eğrisi")]
    [Tooltip("İlk seviye için istenen taban ücret")]
    [SerializeField] private int baseCost = 60;

    [Tooltip("Her seviyede dengeli fiyat katlanma çarpanı")]
    [SerializeField] private float costMultiplier = 1.32f;

    [Header("Bonus Ayarları")]
    [Tooltip("Her seviye başına eklenecek bonus oranı (%2.5 = 0.025f)")]
    [SerializeField] private float bonusPerLevel = 0.025f;

    private const string SaveKey = "Detergent_Upgrade_Level";
    private int _currentLevel = 0;

    public int CurrentLevel => _currentLevel;

    /// <summary>
    /// Örn: Level 0 ise 1.0f (çarpana etki etmez). Level 4 ise 1.10f (%10 ekstra).
    /// </summary>
    public float IncomeMultiplier => 1f + (_currentLevel * bonusPerLevel);

    /// <summary>
    /// UI'da göstermek için yüzde bonusu (Örn: Level 4 ise 10.0 döner).
    /// </summary>
    public float CurrentBonusPercent => _currentLevel * bonusPerLevel * 100f;

    public static event Action<int, int> OnDetergentUpgraded; // (currentLevel, nextCost)

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            _currentLevel = PlayerPrefs.GetInt(SaveKey, 0);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        OnDetergentUpgraded?.Invoke(_currentLevel, GetCurrentCost());
    }

    public int GetCurrentCost()
    {
        return Mathf.RoundToInt(baseCost * Mathf.Pow(costMultiplier, _currentLevel));
    }

    public bool BuyUpgrade()
    {
        if (GameManager.Instance == null) return false;

        int cost = GetCurrentCost();
        if (GameManager.Instance.SpendCash(cost))
        {
            _currentLevel++;
            PlayerPrefs.SetInt(SaveKey, _currentLevel);
            PlayerPrefs.Save();

            Debug.Log($"<color=cyan>[DETERJAN]</color> Seviye: {_currentLevel} | Yeni Bonus: +%{CurrentBonusPercent:F1} | Yeni Fiyat: ${GetCurrentCost()}");
            OnDetergentUpgraded?.Invoke(_currentLevel, GetCurrentCost());
            return true;
        }

        return false;
    }
}