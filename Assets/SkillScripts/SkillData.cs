using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill Tree/Skill")]
public class SkillData : ScriptableObject
{
    [Header("Editör Test / Hile Modu")]
    [Tooltip("Aktif edilirse bu yetenek oyun içinde 0 (Bedava) olur.")]
    public bool freeUnlockInEditor = false;

    [Header("Info")]
    public string skillID;
    public string skillName;

    [TextArea(2, 4)]
    public string description;
    public Sprite icon;

    [Header("Upgrade & Cost Settings")]
    public int maxLevel = 20;
    public int baseCost = 100;
    public int[] costs;

    public enum SkillEffectType
    {
        MachineSpeed             = 0,
        BasketSpeed              = 1,
        IncomeMultiplier         = 2, 
        ExtraXPReward            = 3,
        MaxGroundLimit           = 4,
        MachineCapacity          = 5,
        WorkerThrowSpeed         = 6,

        DirectToMachine          = 7,
        LaundryFlySpeed          = 8,
        GroundDecayDuration      = 9,
        CriticalCashChance       = 10,
        InstantWashChance        = 11,
        SecondMachine            = 12,
        MagnetCursor             = 13,
        MachineDurability        = 14,

        // --- ENDGAME: KİRLİ ÇAMAŞIR FABRİKATÖRÜ ---
        DirtyLaundryFabricator   = 15,
        FabricatorInterval       = 16,
        FabricatorDirtiness      = 17,

        HumanThrowSpeed          = 20,
        TigerThrowSpeed          = 21,
        BabyThrowSpeed           = 24,
        GirlThrowSpeed           = 25,
        AutoWash                 = 22,
        LaundryIncomeMultiplier  = 23,

        // --- AIRCRAFT (UÇAK) YETENEKLERİ ---
        AirCraftThrowSpeed       = 26,
        AirCraftAirdropChance    = 27,
        AirCraftOilDropChance    = 28,

        // --- ALTIN ÇAMAŞIR ---
        GoldenLaundryChance      = 60,
        GoldenLaundryDuration    = 61,

        SockIncomeMultiplier      = 30, 
        BriefIncomeMultiplier     = 35, 
        TShirtIncomeMultiplier    = 31, 
        ShortIncomeMultiplier     = 36, 
        HatIncomeMultiplier       = 32, 
        PillowIncomeMultiplier    = 34, 
        PantIncomeMultiplier      = 33, 
        SkirtGirlIncomeMultiplier = 37, 
        TigerPostIncomeMultiplier = 38, 

        // --- KİRLİLİK & KARGA SİSTEMİ ---
        DirtinessMultiplier         = 40,
        GroundDirtinessAccumulation = 41,
        DetergentPerDirtiness       = 42,
        CrowPoopFrequency           = 43,
        CrowPoopPotency             = 44,
        CrowCount                   = 45,

        // --- SAKIZ ATAN ÇOCUK SİSTEMİ ---
        GumKidCount                 = 50,
        GumFrequency                = 51,
        GumPotency                  = 52,

        // --- BOT TEMİZLİK SİSTEMİ ---
        BotMopCleaning              = 70,

        // --- 2. ODA: KURUTMA SİSTEMİ ---
        VentilatorPower             = 80,
        VentilatorAutoBlow          = 81,

        // --- TRANSFER MAKİNESİ & MANCINIK ---
        TransferMachineSpeed        = 90,
        TransferMachineCapacity     = 91,
        CatapultThrowSpeed          = 92,

        // --- 3. ODA: ÜTÜ SİSTEMİ ---
        IronSpeed                   = 100,
        IronQuality                 = 101,
        AutoIroning                 = 102,
        IronDuration                = 103,

        // --- 4. ODA: BANT & PAKETLEME SİSTEMİ ---
        ConveyorBeltSpeed           = 110,
        PackagingSpeed              = 111,
        
        // --- 5. ODA: KARGO ARACI SİSTEMİ ---
        TruckDeliverySpeed          = 112,
        TruckPayoutQuality          = 113,
        AutoGarageDoor              = 114
    }

    [Header("Effect Settings")]
    public SkillEffectType effectType;

    [Header("Prerequisite / Ön Koşul Bağlantıları")]
    public SkillData prerequisiteSkill;
    public List<SkillData> prerequisiteSkills = new List<SkillData>();

    [Header("Laundry Specific Binding (Kıyafet Şartı)")]
    public LaundryData targetLaundry;

    public float[] levelsValue;

    public bool IsPrerequisiteMet()
    {
        if (effectType == SkillEffectType.VentilatorPower || effectType == SkillEffectType.VentilatorAutoBlow ||
            effectType == SkillEffectType.TransferMachineSpeed || effectType == SkillEffectType.TransferMachineCapacity ||
            effectType == SkillEffectType.CatapultThrowSpeed)
        {
            if (FanManager.Instance != null && !FanManager.Instance.IsDryerRoomUnlocked)
                return false;
        }

        if (effectType == SkillEffectType.PackagingSpeed)
        {
            if (PackagingManager.Instance != null && !PackagingManager.Instance.IsUnlocked)
                return false;
        }
        
        if (effectType == SkillEffectType.TruckDeliverySpeed || effectType == SkillEffectType.TruckPayoutQuality || effectType == SkillEffectType.AutoGarageDoor)
        {
            if (CargoTruckManager.Instance != null && !CargoTruckManager.Instance.IsPurchased)
                return false;
        }

        if (IsLaundrySpecificSkill())
        {
            if (targetLaundry != null && !targetLaundry.isUnlocked)
            {
                return false;
            }
        }

        if (SkillTreeGraphBuilder1.Instance == null) return false;

        if (prerequisiteSkill != null)
        {
            if (SkillTreeGraphBuilder1.Instance.GetLevel(prerequisiteSkill) <= 0) return false;
        }

        if (prerequisiteSkills != null && prerequisiteSkills.Count > 0)
        {
            for (int i = 0; i < prerequisiteSkills.Count; i++)
            {
                SkillData req = prerequisiteSkills[i];
                if (req != null && SkillTreeGraphBuilder1.Instance.GetLevel(req) <= 0)
                {
                    return false;
                }
            }
        }

        return true;
    }

    public bool IsLaundrySpecificSkill()
    {
        return (int)effectType >= 30 && (int)effectType <= 38;
    }

    public bool IsOneTimeSkill()
    {
        return effectType == SkillEffectType.DirectToMachine     ||
               effectType == SkillEffectType.AutoWash             ||
               effectType == SkillEffectType.MagnetCursor         ||
               effectType == SkillEffectType.BotMopCleaning       ||
               effectType == SkillEffectType.AutoIroning          ||
               effectType == SkillEffectType.VentilatorAutoBlow   ||
               effectType == SkillEffectType.AutoGarageDoor;
    }

    public float CalculateTotalValue(int currentLevel)
    {
        if (currentLevel <= 0) return 0f;
        if (!IsPrerequisiteMet()) return 0f;
        if (IsOneTimeSkill()) return 1.0f;

        if (levelsValue != null && levelsValue.Length >= currentLevel)
        {
            return levelsValue[currentLevel - 1];
        }

        return CalculateCurveValue(currentLevel, Mathf.Max(1, maxLevel));
    }

    private void GetEconomyParameters(out int recommendedBaseCost, out float costGrowthMultiplier)
    {
        switch (effectType)
        {
            case SkillEffectType.MaxGroundLimit:
                recommendedBaseCost = 10; costGrowthMultiplier = 1.22f; break;
            case SkillEffectType.GroundDecayDuration:
                recommendedBaseCost = 15; costGrowthMultiplier = 1.24f; break;
            case SkillEffectType.LaundryFlySpeed:
                recommendedBaseCost = 15; costGrowthMultiplier = 1.25f; break;
            case SkillEffectType.BasketSpeed:
                recommendedBaseCost = 20; costGrowthMultiplier = 1.26f; break;
            case SkillEffectType.ExtraXPReward:
                recommendedBaseCost = 30; costGrowthMultiplier = 1.30f; break;

            case SkillEffectType.TransferMachineSpeed:
                recommendedBaseCost = 1200; costGrowthMultiplier = 1.40f; break;
            case SkillEffectType.TransferMachineCapacity:
                recommendedBaseCost = 900; costGrowthMultiplier = 1.35f; break;
            case SkillEffectType.CatapultThrowSpeed:
                recommendedBaseCost = 1500; costGrowthMultiplier = 1.42f; break;

            case SkillEffectType.ConveyorBeltSpeed:
                recommendedBaseCost = 1800; costGrowthMultiplier = 1.38f; break;
            case SkillEffectType.PackagingSpeed:
                recommendedBaseCost = 2500; costGrowthMultiplier = 1.42f; break;
                
            case SkillEffectType.TruckDeliverySpeed:
                recommendedBaseCost = 3000; costGrowthMultiplier = 1.45f; break;
            case SkillEffectType.TruckPayoutQuality:
                recommendedBaseCost = 3500; costGrowthMultiplier = 1.50f; break;
            case SkillEffectType.AutoGarageDoor:
                recommendedBaseCost = 2500; costGrowthMultiplier = 1.0f; break;

            case SkillEffectType.GoldenLaundryChance:
                recommendedBaseCost = 300; costGrowthMultiplier = 1.45f; break;
            case SkillEffectType.GoldenLaundryDuration:
                recommendedBaseCost = 250; costGrowthMultiplier = 1.40f; break;

            case SkillEffectType.BotMopCleaning:
                recommendedBaseCost = 450; costGrowthMultiplier = 1f; break;

            case SkillEffectType.MachineCapacity:
                recommendedBaseCost = 35; costGrowthMultiplier = 1.34f; break;
            case SkillEffectType.MachineSpeed:
                recommendedBaseCost = 40; costGrowthMultiplier = 1.36f; break;
            case SkillEffectType.HumanThrowSpeed:
            case SkillEffectType.WorkerThrowSpeed:
                recommendedBaseCost = 45; costGrowthMultiplier = 1.36f; break;

            case SkillEffectType.BabyThrowSpeed:
                recommendedBaseCost = 65; costGrowthMultiplier = 1.38f; break;
            case SkillEffectType.GirlThrowSpeed:
                recommendedBaseCost = 90; costGrowthMultiplier = 1.40f; break;

            case SkillEffectType.AirCraftThrowSpeed:
                recommendedBaseCost = 180; costGrowthMultiplier = 1.42f; break;
            case SkillEffectType.AirCraftAirdropChance:
                recommendedBaseCost = 250; costGrowthMultiplier = 1.48f; break;
            case SkillEffectType.AirCraftOilDropChance:
                recommendedBaseCost = 160; costGrowthMultiplier = 1.40f; break;

            case SkillEffectType.GroundDirtinessAccumulation:
                recommendedBaseCost = 25; costGrowthMultiplier = 1.30f; break;
            case SkillEffectType.CrowCount:
                recommendedBaseCost = 60; costGrowthMultiplier = 1.45f; break;
            case SkillEffectType.CrowPoopFrequency:
                recommendedBaseCost = 30; costGrowthMultiplier = 1.30f; break;
            case SkillEffectType.DirtinessMultiplier:
                recommendedBaseCost = 45; costGrowthMultiplier = 1.35f; break;
            case SkillEffectType.CrowPoopPotency:
                recommendedBaseCost = 50; costGrowthMultiplier = 1.35f; break;
            case SkillEffectType.DetergentPerDirtiness:
                recommendedBaseCost = 85; costGrowthMultiplier = 1.40f; break;

            case SkillEffectType.GumKidCount:
                recommendedBaseCost = 75; costGrowthMultiplier = 1.45f; break;
            case SkillEffectType.GumFrequency:
                recommendedBaseCost = 35; costGrowthMultiplier = 1.32f; break;
            case SkillEffectType.GumPotency:
                recommendedBaseCost = 55; costGrowthMultiplier = 1.36f; break;

            case SkillEffectType.SockIncomeMultiplier:      
                recommendedBaseCost = 20; costGrowthMultiplier = 1.32f; break;
            case SkillEffectType.BriefIncomeMultiplier:     
                recommendedBaseCost = 35; costGrowthMultiplier = 1.34f; break;
            case SkillEffectType.TShirtIncomeMultiplier:    
                recommendedBaseCost = 50; costGrowthMultiplier = 1.35f; break;
            case SkillEffectType.ShortIncomeMultiplier:     
                recommendedBaseCost = 70; costGrowthMultiplier = 1.36f; break;
            case SkillEffectType.HatIncomeMultiplier:       
                recommendedBaseCost = 95; costGrowthMultiplier = 1.38f; break;
            case SkillEffectType.PillowIncomeMultiplier:    
                recommendedBaseCost = 125; costGrowthMultiplier = 1.39f; break;
            case SkillEffectType.PantIncomeMultiplier:      
                recommendedBaseCost = 165; costGrowthMultiplier = 1.41f; break;
            case SkillEffectType.SkirtGirlIncomeMultiplier: 
                recommendedBaseCost = 215; costGrowthMultiplier = 1.43f; break;
            case SkillEffectType.TigerPostIncomeMultiplier: 
                recommendedBaseCost = 280; costGrowthMultiplier = 1.45f; break;

            case SkillEffectType.CriticalCashChance:
                recommendedBaseCost = 80; costGrowthMultiplier = 1.42f; break;
            case SkillEffectType.InstantWashChance:
                recommendedBaseCost = 110; costGrowthMultiplier = 1.44f; break;
            case SkillEffectType.IncomeMultiplier:
            case SkillEffectType.LaundryIncomeMultiplier:
                recommendedBaseCost = 120; costGrowthMultiplier = 1.46f; break;

            case SkillEffectType.MachineDurability:
                recommendedBaseCost = 250; costGrowthMultiplier = 2.1f; break;
            case SkillEffectType.AutoWash:
                recommendedBaseCost = 350; costGrowthMultiplier = 1f; break;
            case SkillEffectType.MagnetCursor:
                recommendedBaseCost = 800; costGrowthMultiplier = 1f; break;
            case SkillEffectType.DirectToMachine:
                recommendedBaseCost = 2200; costGrowthMultiplier = 1f; break;
            case SkillEffectType.SecondMachine:
                recommendedBaseCost = 1500; costGrowthMultiplier = 1.6f; break;

            case SkillEffectType.DirtyLaundryFabricator:
                recommendedBaseCost = 50000; costGrowthMultiplier = 2.5f; break;
            case SkillEffectType.FabricatorInterval:
                recommendedBaseCost = 4000; costGrowthMultiplier = 1.55f; break;
            case SkillEffectType.FabricatorDirtiness:
                recommendedBaseCost = 5000; costGrowthMultiplier = 1.60f; break;
            
            case SkillEffectType.VentilatorPower:
                recommendedBaseCost = 1500; costGrowthMultiplier = 1.45f; break;
            case SkillEffectType.VentilatorAutoBlow:
                recommendedBaseCost = 3500; costGrowthMultiplier = 1f; break;

            case SkillEffectType.IronSpeed:
                recommendedBaseCost = 800; costGrowthMultiplier = 1.35f; break;
            case SkillEffectType.IronQuality:
                recommendedBaseCost = 1500; costGrowthMultiplier = 1.65f; break;
            case SkillEffectType.AutoIroning:
                recommendedBaseCost = 4500; costGrowthMultiplier = 1f; break;
            case SkillEffectType.IronDuration:
                recommendedBaseCost = 1200; costGrowthMultiplier = 1.55f; break;

            default:
                recommendedBaseCost = 40; costGrowthMultiplier = 1.35f; break;
        }
    }

    private float CalculateCurveValue(int level, int maxLvl)
    {
        if (effectType == SkillEffectType.MachineDurability)
        {
            return Mathf.Clamp01(level * 0.20f);
        }

        if (effectType == SkillEffectType.IronQuality)
        {
            return level;
        }

        if (effectType == SkillEffectType.IronDuration)
        {
            float[] durations = new float[] { 0.55f, 0.40f, 0.25f, 0.12f, 0.0f };
            return durations[Mathf.Clamp(level - 1, 0, durations.Length - 1)];
        }

        if (effectType == SkillEffectType.IronSpeed)
        {
            float prog = (float)level / maxLvl;
            return (float)Math.Round(Mathf.Lerp(0.20f, 1.80f, prog), 2);
        }

        if (effectType == SkillEffectType.ConveyorBeltSpeed)
        {
            float prog = (float)level / maxLvl;
            return (float)Math.Round(Mathf.Lerp(0.20f, 2.50f, prog), 2);
        }

        if (effectType == SkillEffectType.PackagingSpeed)
        {
            float prog = (float)level / maxLvl;
            return (float)Math.Round(Mathf.Lerp(0.25f, 3.00f, prog), 2);
        }
        
        if (effectType == SkillEffectType.TruckDeliverySpeed)
        {
            return level; // 1 ile 5 arası
        }
        
        if (effectType == SkillEffectType.TruckPayoutQuality)
        {
            float[] payouts = new float[] { 0.60f, 0.70f, 0.80f, 0.90f, 1.00f };
            return payouts[Mathf.Clamp(level - 1, 0, payouts.Length - 1)];
        }

        if (effectType == SkillEffectType.DirtyLaundryFabricator)
        {
            return level;
        }

        if (effectType == SkillEffectType.TransferMachineSpeed)
        {
            float prog = (float)level / maxLvl;
            return (float)Math.Round(Mathf.Lerp(0.14f, 0.03f, prog), 3);
        }

        if (effectType == SkillEffectType.TransferMachineCapacity)
        {
            float prog = (float)level / maxLvl;
            return Mathf.RoundToInt(Mathf.Lerp(25f, 150f, prog));
        }

        if (effectType == SkillEffectType.CatapultThrowSpeed)
        {
            float prog = (float)level / maxLvl;
            return (float)Math.Round(Mathf.Lerp(1.0f, 3.5f, prog), 2);
        }

        if (effectType == SkillEffectType.AirCraftAirdropChance)
        {
            float prog = (float)level / maxLvl;
            return (float)Math.Round(Mathf.Lerp(0.08f, 0.60f, prog), 2);
        }

        if (effectType == SkillEffectType.AirCraftOilDropChance)
        {
            float prog = (float)level / maxLvl;
            return (float)Math.Round(Mathf.Lerp(0.05f, 0.25f, prog), 2);
        }

        if (effectType == SkillEffectType.GoldenLaundryChance)
        {
            float prog = (float)level / maxLvl;
            return (float)Math.Round(Mathf.Lerp(0.005f, 0.035f, prog), 3);
        }

        if (effectType == SkillEffectType.GoldenLaundryDuration)
        {
            float prog = (float)level / maxLvl;
            return (float)Math.Round(Mathf.Lerp(8.0f, 14.0f, prog), 1);
        }

        float t = (float)level / maxLvl;
        float curvedT = Mathf.Pow(t, 1.30f);

        switch (effectType)
        {
            case SkillEffectType.FabricatorInterval:
                return (float)Math.Round(Mathf.Lerp(0.30f, 4.0f, curvedT), 2);
            case SkillEffectType.FabricatorDirtiness:
                return (float)Math.Round(Mathf.Lerp(5.0f, 65.0f, curvedT), 1);

            case SkillEffectType.CrowCount:
            case SkillEffectType.GumKidCount:
                return level;

            case SkillEffectType.DirtinessMultiplier:
                return (float)Math.Round(Mathf.Lerp(0.50f, 15.0f, curvedT), 2);
            case SkillEffectType.GroundDirtinessAccumulation:
                return (float)Math.Round(Mathf.Lerp(2.0f, 40.0f, curvedT), 2);
            case SkillEffectType.DetergentPerDirtiness:
                return (float)Math.Round(Mathf.Lerp(0.20f, 5.0f, curvedT), 2);
            
            case SkillEffectType.CrowPoopFrequency:
            case SkillEffectType.GumFrequency:
                return (float)Math.Round(Mathf.Lerp(0.20f, 5.0f, curvedT), 2);

            case SkillEffectType.CrowPoopPotency:
            case SkillEffectType.GumPotency:
                return (float)Math.Round(Mathf.Lerp(10f, 180f, curvedT), 1);

            case SkillEffectType.MaxGroundLimit:
                return Mathf.RoundToInt(Mathf.Lerp(15f, 350f, curvedT));

            case SkillEffectType.HumanThrowSpeed:
            case SkillEffectType.WorkerThrowSpeed:
            case SkillEffectType.TigerThrowSpeed:
            case SkillEffectType.BabyThrowSpeed:
            case SkillEffectType.GirlThrowSpeed:
            case SkillEffectType.AirCraftThrowSpeed:
                return (float)Math.Round(Mathf.Lerp(0.30f, 11.0f, curvedT), 2);

            case SkillEffectType.MachineCapacity:
                return Mathf.RoundToInt(Mathf.Lerp(3f, 145f, curvedT));
            case SkillEffectType.MachineSpeed:
                return (float)Math.Round(Mathf.Lerp(0.25f, 15.0f, curvedT), 2);
            case SkillEffectType.BasketSpeed:
            case SkillEffectType.LaundryFlySpeed:
                return (float)Math.Round(Mathf.Lerp(0.30f, 10.0f, curvedT), 2);
            case SkillEffectType.GroundDecayDuration:
                return (float)Math.Round(Mathf.Lerp(3.0f, 65.0f, t), 1);
            case SkillEffectType.CriticalCashChance:
                return (float)Math.Round(Mathf.Lerp(0.025f, 0.50f, t), 3);
            case SkillEffectType.InstantWashChance:
                return (float)Math.Round(Mathf.Lerp(0.015f, 0.35f, t), 3);

            case SkillEffectType.IncomeMultiplier:
            case SkillEffectType.ExtraXPReward:
                return (float)Math.Round(Mathf.Lerp(0.20f, 12.0f, curvedT), 2);

            case SkillEffectType.SockIncomeMultiplier:
            case SkillEffectType.BriefIncomeMultiplier:
            case SkillEffectType.TShirtIncomeMultiplier:
            case SkillEffectType.ShortIncomeMultiplier:
            case SkillEffectType.HatIncomeMultiplier:
            case SkillEffectType.PillowIncomeMultiplier:
            case SkillEffectType.PantIncomeMultiplier:
            case SkillEffectType.SkirtGirlIncomeMultiplier:
            case SkillEffectType.TigerPostIncomeMultiplier:
            case SkillEffectType.LaundryIncomeMultiplier:
                return (float)Math.Round(Mathf.Lerp(0.25f, 25.0f, curvedT), 2);

            case SkillEffectType.VentilatorPower:
                return (float)Math.Round(Mathf.Lerp(0.20f, 6.0f, curvedT), 2);

            case SkillEffectType.VentilatorAutoBlow:
                return 1.0f;

            default:
                return level * 0.25f;
        }
    }

    public string GetDefaultSkillName()
    {
        return effectType switch
        {
            SkillEffectType.IronSpeed                   => "Lightweight Steam Iron",
            SkillEffectType.IronQuality                 => "Pressing Precision",
            SkillEffectType.AutoIroning                 => "Pneumatic Auto-Press",
            SkillEffectType.IronDuration                => "Rapid Steam Press",
            SkillEffectType.ConveyorBeltSpeed           => "Overclocked Conveyor Belt",
            SkillEffectType.PackagingSpeed              => "Hydraulic Packaging Turbo",
            SkillEffectType.TruckDeliverySpeed          => "Express Courier Logistics",
            SkillEffectType.TruckPayoutQuality          => "Premium Shipping Contracts",
            SkillEffectType.AutoGarageDoor              => "Automatic Garage Door Sensor",
            SkillEffectType.BotMopCleaning              => "Bot Sanitation Module",
            SkillEffectType.DirtyLaundryFabricator      => "Industrial Laundry Fabricator",
            SkillEffectType.FabricatorInterval          => "Conveyor Overclock",
            SkillEffectType.FabricatorDirtiness         => "Hazardous Chemical Stainer",
            SkillEffectType.MachineDurability           => "Industrial Reinforced Parts",
            SkillEffectType.TransferMachineSpeed        => "High-Speed Pneumatic Tubes",
            SkillEffectType.TransferMachineCapacity     => "Reinforced Storage Hopper",
            SkillEffectType.CatapultThrowSpeed          => "Hydraulic Catapult Overclock",

            SkillEffectType.AirCraftThrowSpeed          => "Twin-Turboprop Boost",
            SkillEffectType.AirCraftAirdropChance       => "Parachute Supply Crate",
            SkillEffectType.AirCraftOilDropChance       => "Engine Oil Leak",

            SkillEffectType.CrowCount                   => "Crow Flock",
            SkillEffectType.DirtinessMultiplier         => "Stubborn Stains",
            SkillEffectType.GroundDirtinessAccumulation => "Dust Magnet",
            SkillEffectType.DetergentPerDirtiness       => "Foam Extractor",
            SkillEffectType.CrowPoopFrequency           => "Aggressive Digestion",
            SkillEffectType.CrowPoopPotency             => "Toxic Splat",
            
            SkillEffectType.GumKidCount                 => "Troublemaker Squad",
            SkillEffectType.GumFrequency                => "Chain Chewer",
            SkillEffectType.GumPotency                  => "Mega Splat Bubble",

            SkillEffectType.MachineSpeed                => "Turbo Spin Motor",
            SkillEffectType.MachineCapacity             => "Heavy-Duty Drum",
            SkillEffectType.BasketSpeed                 => "Swift Basket Wheels",
            SkillEffectType.IncomeMultiplier            => "Golden Detergent",
            SkillEffectType.ExtraXPReward               => "Mastery Training",
            SkillEffectType.MaxGroundLimit              => "Expanded Floor Space",
            SkillEffectType.WorkerThrowSpeed            => "Hyper Throw Training",
            SkillEffectType.HumanThrowSpeed             => "Worker Adrenaline",
            SkillEffectType.TigerThrowSpeed             => "Feral Tiger Instinct",
            SkillEffectType.BabyThrowSpeed              => "Toddler Tantrum Throw",
            SkillEffectType.GirlThrowSpeed              => "Rapid Girl Precision",
            SkillEffectType.DirectToMachine             => "Direct Chute System",
            SkillEffectType.LaundryFlySpeed             => "Aerodynamic Folding",
            SkillEffectType.GroundDecayDuration         => "Stain Shield Coating",
            SkillEffectType.CriticalCashChance          => "Lucky Pocket Change",
            SkillEffectType.InstantWashChance           => "Flash Wash Cycle",
            SkillEffectType.SecondMachine               => "Twin Washer Setup",
            SkillEffectType.MagnetCursor                => "Magnetic Collector",
            SkillEffectType.AutoWash                    => "Smart Auto-Starter",
            SkillEffectType.LaundryIncomeMultiplier     => "Premium Fabric Care",
            SkillEffectType.SockIncomeMultiplier        => "Luxury Sock Care",
            SkillEffectType.BriefIncomeMultiplier       => "Silk Underwear Wash",
            SkillEffectType.TShirtIncomeMultiplier      => "Crisp T-Shirt Press",
            SkillEffectType.ShortIncomeMultiplier       => "Sport Shorts Treatment",
            SkillEffectType.HatIncomeMultiplier         => "Crown Hat Restoration",
            SkillEffectType.PillowIncomeMultiplier      => "Velvet Pillow Fluffing",
            SkillEffectType.PantIncomeMultiplier        => "Denim Master Wash",
            SkillEffectType.SkirtGirlIncomeMultiplier   => "Designer Skirt Care",
            SkillEffectType.TigerPostIncomeMultiplier   => "Skyrockets the payout of rare Tiger Pelts for ultimate endgame grind!",
            SkillEffectType.VentilatorPower             => "Industrial Fan Motor",
            SkillEffectType.VentilatorAutoBlow          => "Gale Force Auto-Chute",
            _                                           => "Laundry Upgrade"
        };
    }

    public string GetDefaultEnglishDescription()
    {
        return effectType switch
        {
            SkillEffectType.IronSpeed                   => "Reduces iron friction across 10 levels, significantly increasing mouse dragging and gliding speed.",
            SkillEffectType.AutoIroning                 => "Equips irons with autonomous tracking sensors. Free irons automatically glide to and press unironed clothes on the table!",
            SkillEffectType.IronQuality                 => "Sharpens crease removal precision across 5 levels. Each rank embeds a higher Quality Score into pressed garments!",
            SkillEffectType.IronDuration                => "Reduces active ironing scrub duration across 5 levels. At Level 1, irons rub briefly; at Level 5, pressing is instantaneous!",
            SkillEffectType.ConveyorBeltSpeed           => "Increases laundry transit velocity across the vertical wall conveyor belt by up to 250%.",
            SkillEffectType.PackagingSpeed              => "Accelerates garment intake, shortens hydraulic press duration, and speeds up packaged crate sliding.",
            SkillEffectType.TruckDeliverySpeed          => "Improves truck logistics! Levels 1-5 increase truck movement speed by up to 80% and heavily reduce waiting delays.",
            SkillEffectType.TruckPayoutQuality          => "Renegotiate your shipping contracts! Levels 1-5 gradually remove the shipping penalties, maximizing your final payload cash!",
            SkillEffectType.AutoGarageDoor              => "Installs an automated scanner on your exterior garage door so the truck never has to wait for you to open it!",
            SkillEffectType.BotMopCleaning              => "Equips worker bots with mini scrubbing pads. When no laundry is available or machines are full, bots immediately wipe away dirty floor puddles!",
            SkillEffectType.DirtyLaundryFabricator      => "Constructs up to 3 giant industrial machines that synthesize and shoot endless dirty laundry onto the floor automatically!",
            SkillEffectType.FabricatorInterval          => "Overclocks the fabricator's exhaust pipes across 10 levels, drastically increasing laundry production speed.",
            SkillEffectType.FabricatorDirtiness         => "Injects chemical sludge across 10 levels, heavily increasing dirtiness and detergent payout when washed.",
            SkillEffectType.MachineDurability           => "Reinforces internal washer components. Reduces breakdown chance by 20% per level. At Level 5, washers NEVER break down!",
            SkillEffectType.TransferMachineSpeed        => "Overclocks pneumatic transfer tubes, drastically increasing item throughput to match end-game catapult speeds.",
            SkillEffectType.TransferMachineCapacity     => "Expands internal hopper storage capacity, preventing queue blockages during peak operational surges.",
            SkillEffectType.CatapultThrowSpeed          => "Upgrades catapult hydraulic winches, reducing launch delays and speeding up projectile flight times.",

            SkillEffectType.AirCraftThrowSpeed          => "Supercharges the aircraft's engines and flight frequency, dropping laundry across the facility much faster.",
            SkillEffectType.AirCraftAirdropChance       => "Increases the chance of dropping a rare parachute supply crate packed with massive laundry bundles!",
            SkillEffectType.AirCraftOilDropChance       => "Causes the aircraft's worn turbines to drip thick black motor oil, intensely staining laundry for massive detergent rewards!",

            SkillEffectType.CrowCount                   => "Attracts crows to circle over the laundromat. Each level summons another crow!",
            SkillEffectType.DirtinessMultiplier         => "Laundry gets thrown onto the ground with much tougher stains, increasing base dirtiness.",
            SkillEffectType.GroundDirtinessAccumulation => "Laundry gathers dust faster while sitting on the floor, piling up dirtiness over time.",
            SkillEffectType.DetergentPerDirtiness       => "Washing machines become more efficient at extracting detergent from heavily soiled laundry.",
            SkillEffectType.CrowPoopFrequency           => "Makes the crows poop much more frequently across the laundromat floor.",
            SkillEffectType.CrowPoopPotency             => "Greatly increases the dirtiness amount applied to laundry hit by crow droppings.",
            
            SkillEffectType.GumKidCount                 => "Hires street kids to hang around and spit sticky gum across the shop floor. More kids per level!",
            SkillEffectType.GumFrequency                => "Kids chew and blow sticky bubblegum much faster, throwing them at a rapid pace.",
            SkillEffectType.GumPotency                  => "Makes bubblegum larger and extra sticky, heavily increasing dirtiness applied on splash.",

            SkillEffectType.MachineSpeed                => "Drastically reduces the 8s base washing time. Turns the washer into a jet engine at max level!",
            SkillEffectType.MachineCapacity             => "Expands the 5-item drum capacity up to a massive 150-item industrial load.",
            SkillEffectType.BasketSpeed                 => "Increases basket movement and transfer speed across the laundromat.",
            SkillEffectType.IncomeMultiplier            => "Multiplies total cash earned from all completed wash cycles.",
            SkillEffectType.ExtraXPReward               => "Boosts experience points gained from collecting and washing laundry.",
            SkillEffectType.MaxGroundLimit              => "Expands floor space up to 350 items so fast workers never get blocked!",
            SkillEffectType.WorkerThrowSpeed            => "Makes workers throw dirty laundry much faster. Insane rapid-fire at level 20!",
            SkillEffectType.HumanThrowSpeed             => "Boosts human worker throwing speed into an unstoppable laundry storm.",
            SkillEffectType.TigerThrowSpeed             => "Makes tigers drop rare pelts at a frantic, high-speed pace.",
            SkillEffectType.BabyThrowSpeed              => "Makes babies toss dirty clothes and diapers at an energetic, chaotic speed.",
            SkillEffectType.GirlThrowSpeed              => "Boosts helper girl throwing speed, tossing fashionable clothes rapidly across the floor.",
            SkillEffectType.DirectToMachine             => "Collected laundry flies straight into available washing machines, bypassing the basket.",
            SkillEffectType.LaundryFlySpeed             => "Increases the flying speed of collected clothes through the air.",
            SkillEffectType.GroundDecayDuration         => "Prevents clothes on the floor from decaying and disappearing for a much longer time.",
            SkillEffectType.CriticalCashChance          => "Grants a chance to earn double cash when collecting or washing laundry.",
            SkillEffectType.InstantWashChance           => "Flash Wash Cycle",
            SkillEffectType.SecondMachine               => "Twin Washer Setup",
            SkillEffectType.MagnetCursor                => "Magnetic Collector",
            SkillEffectType.AutoWash                    => "Smart Auto-Starter",
            SkillEffectType.LaundryIncomeMultiplier     => "Premium Fabric Care",
            SkillEffectType.SockIncomeMultiplier        => "Luxury Sock Care",
            SkillEffectType.BriefIncomeMultiplier       => "Silk Underwear Wash",
            SkillEffectType.TShirtIncomeMultiplier      => "Crisp T-Shirt Press",
            SkillEffectType.ShortIncomeMultiplier       => "Sport Shorts Treatment",
            SkillEffectType.HatIncomeMultiplier         => "Crown Hat Restoration",
            SkillEffectType.PillowIncomeMultiplier      => "Velvet Pillow Fluffing",
            SkillEffectType.PantIncomeMultiplier        => "Denim Master Wash",
            SkillEffectType.SkirtGirlIncomeMultiplier   => "Designer Skirt Care",
            SkillEffectType.TigerPostIncomeMultiplier   => "Skyrockets the payout of rare Tiger Pelts for ultimate endgame grind!",
            SkillEffectType.VentilatorPower             => "Upgrades the drying fan motors. Drastically increases fan rotation speed and how fast wet laundry gets dried.",
            SkillEffectType.VentilatorAutoBlow          => "Gale Force Auto-Chute",
            _                                           => "Upgrades laundry operations."
        };
    }

    [ContextMenu("1. Bu Yetenegi Dengeli Uret")]
    public void GenerateBalancedLevels()
    {
        if (effectType == SkillEffectType.IronQuality || 
            effectType == SkillEffectType.IronDuration || 
            effectType == SkillEffectType.MachineDurability || 
            effectType == SkillEffectType.GoldenLaundryDuration ||
            effectType == SkillEffectType.TruckDeliverySpeed ||
            effectType == SkillEffectType.TruckPayoutQuality)
        {
            maxLevel = 5;
        }
        else if (effectType == SkillEffectType.DirtyLaundryFabricator)
        {
            maxLevel = 3;
        }
        else if (effectType == SkillEffectType.IronSpeed ||
                 effectType == SkillEffectType.ConveyorBeltSpeed ||
                 effectType == SkillEffectType.PackagingSpeed ||
                 effectType == SkillEffectType.FabricatorInterval || 
                 effectType == SkillEffectType.FabricatorDirtiness || 
                 effectType == SkillEffectType.AirCraftAirdropChance ||
                 effectType == SkillEffectType.AirCraftOilDropChance ||
                 effectType == SkillEffectType.TransferMachineSpeed ||
                 effectType == SkillEffectType.TransferMachineCapacity ||
                 effectType == SkillEffectType.CatapultThrowSpeed ||
                 effectType == SkillEffectType.GoldenLaundryChance)
        {
            maxLevel = 10;
        }

        GetEconomyParameters(out int recBaseCost, out float growthMult);
        baseCost = recBaseCost;

        skillName = GetDefaultSkillName();
        description = GetDefaultEnglishDescription();

        if (string.IsNullOrWhiteSpace(skillID))
        {
            skillID = effectType.ToString();
        }

        if (IsOneTimeSkill())
        {
            maxLevel = 1;
            costs = new int[1] { baseCost };
            levelsValue = new float[1] { 1f };
#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
            return;
        }

        if (costs == null || costs.Length != maxLevel) costs = new int[maxLevel];
        if (levelsValue == null || levelsValue.Length != maxLevel) levelsValue = new float[maxLevel];

        for (int i = 0; i < maxLevel; i++)
        {
            double rawCost = baseCost * Math.Pow(growthMult, i);
            int roundedCost = RoundToNiceNumber((long)Math.Round(rawCost));
            costs[i] = roundedCost;
            levelsValue[i] = CalculateCurveValue(i + 1, maxLevel);
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(this);
#endif
        Debug.Log($"<color=green>[SkillData]</color> '{skillName}' ({effectType}) {maxLevel} Seviye olarak dengelendi! Lvl 1: {costs[0]} -> Max: {costs[maxLevel - 1]}");
    }

    private int RoundToNiceNumber(long val)
    {
        if (val > int.MaxValue) return int.MaxValue;
        if (val < 50) return (int)val;
        if (val < 500) return (int)(Math.Round(val / 5.0) * 5);
        if (val < 5000) return (int)(Math.Round(val / 25.0) * 25);
        if (val < 50000) return (int)(Math.Round(val / 100.0) * 100);
        if (val < 500000) return (int)(Math.Round(val / 500.0) * 500);
        return (int)(Math.Round(val / 2500.0) * 2500);
    }
}