using UnityEngine;

public enum QuestObjectiveType
{
    // Temel Toplama & Yıkama
    CollectLaundryFromGround, 
    WashLaundries,            
    DryLaundries,             
    IronLaundries,            
    PackBoxes,                
    DeliverPackages,          
    
    // Ekonomi & Harcama
    EarnCash,                 
    SpendCash,                
    SpendDetergent,           
    
    // Satın Almalar & Geliştirmeler
    HireWorker,               
    HireGirl,
    HireBaby,
    HireTiger,
    BuyAircraft,
    BuyMachine,               
    BuyThrower,
    BuyFan,                   
    BuyCatapult,              
    BuyTransferMachine,       
    BuyIron,                  
    BuyPackagingMachine,      
    BuyAutoBot,               
    UpgradeBasket,            
    
    // Odalar & Koleksiyon
    UnlockRoom,               
    UnlockAllLaundries,
    
    // Skiller
    OpenSkillTree,            
    UnlockSpecificSkill,      
    UnlockAnySkillCount,      
    MaxAllSkills,
    
    // Çeşitli
    CleanFloor,               
    RepairMachine,            
    StartCombi                
}

public enum QuestPhase
{
    Tutorial,
    Intro,   
    Mid,     
    EndGame  
}

[CreateAssetMenu(fileName = "NewQuest", menuName = "Tycoon/Quest Data")]
public class QuestData : ScriptableObject
{
    [Header("Görev Bilgileri")]
    public string questID;
    public string questTitle;

    [Header("Hedef ve Kategori")]
    public QuestObjectiveType objectiveType;
    public int targetAmount = 1;
    
    [Header("Faz ve Zorluk")]
    public QuestPhase phase = QuestPhase.Intro;
    public int baseRewardWeight = 50;

    [Header("Spesifik Hedefler (Opsiyonel)")]
    [Tooltip("Sadece UnlockSpecificSkill türü için geçerlidir.")]
    public SkillData.SkillEffectType targetSkillEffect = SkillData.SkillEffectType.MachineSpeed;

    [Header("Görseller")]
    public Sprite customBackgroundSprite;
    public Sprite customIconSprite;

    [Header("Steam Achievement (Opsiyonel)")]
    public string steamAchievementApiName;
}