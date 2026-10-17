using System;
using UnityEngine;

[DefaultExecutionOrder(-200)]
public class SkillTreeManager : MonoBehaviour
{
    public static SkillTreeManager Instance;
    public static event Action OnSkillDataReady;

    private void Awake()
    {
        Instance = this;
    }

    public void TriggerDataReady()
    {
        OnSkillDataReady?.Invoke();
    }

    /// <summary>
    /// Tek seferlik veya seviye gerektiren kontroller için seviye kontrolü
    /// </summary>
    public int GetLevelByEffectType(SkillData.SkillEffectType type)
    {
        // Önce doğrudan graph builder üzerindeki gerçek hesaplanmış seviyeyi veya PlayerPrefs'i oku
        if (SkillTreeGraphBuilder1.Instance != null)
        {
            float val = SkillTreeGraphBuilder1.Instance.GetTotalCalculatedEffectValue(type);
            if (val > 0f) return Mathf.Max(1, Mathf.RoundToInt(val));
        }

        return PlayerPrefs.GetInt("Skill_Effect_" + type.ToString(), 0);
    }

    /// <summary>
    /// KESİN DÜZELTME: Eski sabit katsayılar (0.15f, 0.10f) kaldırıldı!
    /// SkillData'nın 20 seviyelik ürettiği gerçek devasa çarpanları doğrudan GraphBuilder'dan çeker.
    /// </summary>
    public float GetTotalEffectValue(SkillData.SkillEffectType type)
    {
        // 1. Doğrudan canlı GraphBuilder motorundan oku (En hızlı ve sıfır hata)
        if (SkillTreeGraphBuilder1.Instance != null)
        {
            return SkillTreeGraphBuilder1.Instance.GetTotalCalculatedEffectValue(type);
        }

        // 2. Fallback: PlayerPrefs float değerini oku
        return PlayerPrefs.GetFloat("Skill_Effect_" + type.ToString() + "_Float", 
               PlayerPrefs.GetInt("Skill_Effect_" + type.ToString(), 0));
    }

    public float GetLaundryIncomeBonus(LaundryData laundry)
    {
        if (SkillTreeGraphBuilder1.Instance != null)
        {
            return SkillTreeGraphBuilder1.Instance.GetLaundryIncomeBonus(laundry);
        }
        return 0f;
    }

    public void RefreshFromGraphBuilder1() { }
}