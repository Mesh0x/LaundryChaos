using UnityEngine;

[CreateAssetMenu(fileName = "MachineStateData", menuName = "Tycoon/Machine State Data")]
public class MachineStateData : ScriptableObject
{
    [Header("Taban Ayarlar (Başlangıç Değerleri)")]
    [SerializeField] private int baseCapacity = 5;
    [SerializeField] private float baseWashDuration = 3f;
    [SerializeField] private int baseRewardPerWash = 1;

    // === CANLI HESAPLANAN DİNAMİK ÖZELLİKLER ===

    public int Capacity
    {
        get
        {
            float bonus = SkillTreeManager.Instance != null 
                ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.MachineCapacity) 
                : 0f;
            return baseCapacity + Mathf.RoundToInt(bonus);
        }
    }

    public float WashDuration
    {
        get
        {
            float speedBonus = SkillTreeManager.Instance != null 
                ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.MachineSpeed) 
                : 0f;
            
            // Hız bonusu arttıkça yıkama süresi kısalır
            return baseWashDuration / (1f + speedBonus);
        }
    }

    public int RewardPerWash
    {
        get
        {
            float xpBonus = SkillTreeManager.Instance != null 
                ? SkillTreeManager.Instance.GetTotalEffectValue(SkillData.SkillEffectType.ExtraXPReward) 
                : 0f;
            return Mathf.RoundToInt(baseRewardPerWash * (1f + xpBonus));
        }
    }

    public bool IsDirectToMachineUnlocked
    {
        get
        {
            if (SkillTreeManager.Instance == null) return false;
            return SkillTreeManager.Instance.GetLevelByEffectType(SkillData.SkillEffectType.DirectToMachine) > 0;
        }
    }
}