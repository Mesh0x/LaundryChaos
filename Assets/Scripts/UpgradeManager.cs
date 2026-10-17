using System;
using System.Collections.Generic;
using UnityEngine;

public class UpgradeManager : MonoBehaviour
{
    public static UpgradeManager Instance { get; private set; }

    // Her SkillData'nın seviyesini merkezi olarak burada tutuyoruz
    private Dictionary<SkillData, int> upgradeLevels = new();

    public static event Action<SkillData, int> OnUpgradeApplied;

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

    public int GetLevel(SkillData data)
    {
        if (data == null) return 0;
        return upgradeLevels.TryGetValue(data, out int lvl) ? lvl : 0;
    }

    public int GetCost(SkillData data, int baseCost, float costMultiplier)
    {
        if (data == null) return 0;

        int currentLvl = GetLevel(data);

        // Eğer SkillData içinde costs dizisi varsa öncelikli onu kullan
        if (data.costs != null && data.costs.Length > 0)
        {
            if (currentLvl < data.costs.Length)
                return data.costs[currentLvl];
            return data.costs[data.costs.Length - 1];
        }

        // Dizi yoksa formülle maliyet üret
        return Mathf.RoundToInt(baseCost * Mathf.Pow(costMultiplier, currentLvl));
    }

    public bool TryUpgrade(SkillData data, int baseCost, float costMultiplier)
    {
        if (data == null || GameManager.Instance == null) return false;

        int currentLvl = GetLevel(data);
        if (currentLvl >= data.maxLevel) return false;

        int cost = GetCost(data, baseCost, costMultiplier);

        if (GameManager.Instance.CurrentCash < cost) return false;

        // Harca ve seviye artır
        GameManager.Instance.SpendCash(cost);

        if (!upgradeLevels.ContainsKey(data))
            upgradeLevels[data] = 0;

        upgradeLevels[data]++;

        Debug.Log($"<color=green>✅ [GELİŞTİRİLDİ]:</color> {data.skillName} -> Seviye {upgradeLevels[data]}");

        OnUpgradeApplied?.Invoke(data, upgradeLevels[data]);
        return true;
    }

    // Makine, sepet veya işçilerin hız/kapasite değerlerini okuyacağı evrensel metot
    public float GetTotalEffectValue(SkillData.SkillEffectType type)
    {
        float totalBonus = 0f;
        foreach (var pair in upgradeLevels)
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
        foreach (var pair in upgradeLevels)
        {
            if (pair.Key != null && pair.Key.effectType == type && pair.Value > 0)
                return true;
        }
        return false;
    }
}