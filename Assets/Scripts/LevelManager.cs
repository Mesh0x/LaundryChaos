using System;
using UnityEngine;

public class LevelManager : MonoBehaviour
{
    public static LevelManager Instance { get; private set; }

    [Header("Bakiye Ayarları")]
    [SerializeField] private int totalXP = 0; 

    public int TotalXP => totalXP;

    public static event Action<int> OnXPChanged;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            LoadLevelData(); 
        }
        else if (Instance != this)
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        OnXPChanged?.Invoke(totalXP);
    }

    public void AddXP(int amount)
    {
        totalXP += amount;
        Debug.Log($"[BAKİYE] +${amount} eklendi! Güncel Bakiye: ${totalXP}");

        SaveLevelData();
        OnXPChanged?.Invoke(totalXP);
    }

    public bool SpendXP(int amount)
    {
        if (totalXP >= amount)
        {
            totalXP -= amount;
            Debug.Log($"[BAKİYE] -${amount} harcandı! Kalan Bakiye: ${totalXP}");
            
            SaveLevelData();
            OnXPChanged?.Invoke(totalXP);
            return true;
        }

        Debug.LogWarning($"[BAKİYE] Yetersiz! Gerekli: ${amount}, Mevcut: ${totalXP}");
        return false;
    }

    private void SaveLevelData()
    {
        PlayerPrefs.SetInt("Saved_TotalXP", totalXP);
        PlayerPrefs.Save();
    }

    private void LoadLevelData()
    {
        totalXP = PlayerPrefs.GetInt("Saved_TotalXP", 0);
    }
}