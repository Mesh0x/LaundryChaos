using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "NewCharacterType", menuName = "Laundromat/Character Type Data")]
public class CharacterTypeData : ScriptableObject
{
    public string typeId = "Worker";
    public string characterName = "Worker Bot";
    
    [Header("Satın Alma Sınırı")]
[Tooltip("Bu karakterden en fazla kaç adet satın alınabilir? (0 veya daha küçükse sınırsız)")]
public int maxPurchaseLimit = 5;

    [Header("Görsel (Hata Veren Kısım)")]
    public GameObject prefab; // YENİ: Eksik olan prefab tanımı buraya eklendi!

    [Header("Throw Settings")]
    public float baseThrowInterval = 1.0f;
    public bool affectedBySkillTree = true;
    public SkillData.SkillEffectType speedEffectType = SkillData.SkillEffectType.WorkerThrowSpeed;

    [Header("Laundry Pool")]
    public List<LaundryData> laundryPool = new List<LaundryData>();

    [Header("Economy")]
    public int baseCost = 150;
    public float costMultiplier = 1.35f;

    // Anlık Ağırlıklı (Weighted) Rastgele Seçim
    public LaundryData GetRandomLaundry()
    {
        if (laundryPool == null || laundryPool.Count == 0) return null;

        // 1. Sadece kilidi AÇIK olan kıyafetleri geçici bir listeye al
        List<LaundryData> unlockedLaundries = new List<LaundryData>();
        int totalWeight = 0;

        foreach (var data in laundryPool)
        {
            if (data != null && data.isUnlocked)
            {
                unlockedLaundries.Add(data);
                totalWeight += data.spawnWeight;
            }
        }

        // Eğer hiç açık kıyafet yoksa (hata durumu), varsayılan olarak havuzdaki ilkini ver (çorap vb.)
        if (unlockedLaundries.Count == 0)
        {
            return laundryPool[0]; 
        }

        // 2. Rastgele ağırlık çek
        int randomValue = Random.Range(0, totalWeight);
        int currentWeight = 0;

        foreach (var data in unlockedLaundries)
        {
            currentWeight += data.spawnWeight;
            if (randomValue < currentWeight)
            {
                return data;
            }
        }

        return unlockedLaundries[unlockedLaundries.Count - 1]; // Fallback
    }
}