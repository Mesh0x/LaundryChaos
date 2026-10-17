using System;
using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-500)]
public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    private const string PREFS_EFFECT_PREFIX = "Skill_Effect_";

    private Dictionary<SkillData.SkillEffectType, int> _unlockedSkillCounts = new();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            LoadAllData();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    public void LoadAllData()
    {
        _unlockedSkillCounts.Clear();

        foreach (SkillData.SkillEffectType type in Enum.GetValues(typeof(SkillData.SkillEffectType)))
        {
            _unlockedSkillCounts[type] = PlayerPrefs.GetInt(PREFS_EFFECT_PREFIX + type.ToString(), 0);
        }

        Debug.Log("<color=green>[SAVE MANAGER]</color> Tüm veriler başarıyla belleğe alındı.");
    }

    public int GetSkillLevel(SkillData.SkillEffectType type)
    {
        if (_unlockedSkillCounts.TryGetValue(type, out int level))
        {
            return level;
        }
        return 0;
    }

    public void AddSkillLevel(SkillData.SkillEffectType type, int amount = 1)
    {
        int current = GetSkillLevel(type);
        current += amount;
        _unlockedSkillCounts[type] = current;

        PlayerPrefs.SetInt(PREFS_EFFECT_PREFIX + type.ToString(), current);
        PlayerPrefs.Save();
    }

    // WebGL'de tarayıcı sekmesi alta alındığında veya tık başka yere gittiğinde garanti kayıt
    private void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus) PlayerPrefs.Save();
    }

    private void OnApplicationPause(bool pauseStatus)
    {
        if (pauseStatus) PlayerPrefs.Save();
    }

    private void OnApplicationQuit()
    {
        PlayerPrefs.Save();
    }

    [ContextMenu("Sadece Skill Verilerini Sıfırla")]
    public void ResetSkillDataOnly()
    {
        foreach (SkillData.SkillEffectType type in Enum.GetValues(typeof(SkillData.SkillEffectType)))
        {
            PlayerPrefs.DeleteKey(PREFS_EFFECT_PREFIX + type.ToString());
        }

        PlayerPrefs.Save();
        LoadAllData();
        Debug.Log("<color=yellow>[SAVE MANAGER]</color> Sadece skill kayıtları sıfırlandı.");
        // Eski kayıtlı kıyafetleri de sil
        
    }

    [ContextMenu("Laundryleri sill")]
    public void LaundrySil()
    {
        LaundryData[] allLaundries = Resources.FindObjectsOfTypeAll<LaundryData>();
        foreach (var data in allLaundries)
        {
            PlayerPrefs.DeleteKey("LaundryUnlocked_" + data.name);
        }
        PlayerPrefs.Save();
    }
}