using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewCharacterType", menuName = "Laundry Chaos/Character Type Data")]
public class CharacterTypeData : ScriptableObject
{
    [Header("Kimlik")]
    public string typeId = "Worker";
    public GameObject prefab;
    
    [Header("Atacağı Eşyalar (Havuz)")]
    public List<LaundryData> laundryPool = new List<LaundryData>();

    [Header("Ekonomi")]
    public int baseCost = 150;
    public float costMultiplier = 1.42f;

    [Header("Fırlatma Hız Ayarları")]
    public float baseThrowInterval = 2.0f;
    public float minThrowInterval = 0.5f;
    public bool affectedBySkillTree = true;

    // === BURAYI EKLE ===
    [Tooltip("Bu karakterin atış hızını hangi Skill artıracak?")]
    public SkillData.SkillEffectType speedEffectType = SkillData.SkillEffectType.HumanThrowSpeed;

    /// <summary>
    /// Havuzdaki açık eşyalar arasından ağırlıklı rastgele seçim yapar.
    /// </summary>
    public LaundryData GetRandomLaundry()
    {
        if (laundryPool == null || laundryPool.Count == 0) return null;

        List<LaundryData> unlocked = new List<LaundryData>();
        int totalWeight = 0;

        for (int i = 0; i < laundryPool.Count; i++)
        {
            LaundryData data = laundryPool[i];
            if (data != null && data.isUnlocked)
            {
                unlocked.Add(data);
                totalWeight += Mathf.Max(1, data.spawnWeight);
            }
        }

        if (unlocked.Count == 0) 
            return laundryPool[0];

        if (unlocked.Count == 1) 
            return unlocked[0];

        int roll = Random.Range(0, totalWeight);
        int currentSum = 0;

        for (int i = 0; i < unlocked.Count; i++)
        {
            currentSum += Mathf.Max(1, unlocked[i].spawnWeight);
            if (roll < currentSum) return unlocked[i];
        }

        return unlocked[0];
    }
}