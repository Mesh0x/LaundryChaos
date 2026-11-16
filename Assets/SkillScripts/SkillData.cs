using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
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

    public string LocalizedName
    {
        get
        {
            string key = $"so_skilldata_{SanitizeKey(name)}_skillname";
            string translated = Loc.Get(key);
            return translated == key ? skillName : translated;
        }
    }

    public string LocalizedDescription
    {
        get
        {
            string key = $"so_skilldata_{SanitizeKey(name)}_description";
            string translated = Loc.Get(key);
            return translated == key ? description : translated;
        }
    }

    private static string SanitizeKey(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "item";
        string clean = Regex.Replace(raw.Trim().ToLowerInvariant(), @"[^a-z0-9]+", "_").Trim('_');
        if (clean.Length > 32) clean = clean.Substring(0, 32).TrimEnd('_');
        return string.IsNullOrEmpty(clean) ? "item" : clean;
    }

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

        DirtyLaundryFabricator   = 15,
        FabricatorInterval       = 16,
        FabricatorDirtiness      = 17,

        HumanThrowSpeed          = 20,
        TigerThrowSpeed          = 21,
        BabyThrowSpeed           = 24,
        GirlThrowSpeed           = 25,
        AutoWash                 = 22,
        LaundryIncomeMultiplier  = 23,

        AirCraftThrowSpeed       = 26,
        AirCraftAirdropChance    = 27,
        AirCraftOilDropChance    = 28,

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

        DirtinessMultiplier         = 40,
        GroundDirtinessAccumulation = 41,
        DetergentPerDirtiness       = 42,
        CrowPoopFrequency           = 43,
        CrowPoopPotency             = 44,
        CrowCount                   = 45,

        GumKidCount                 = 50,
        GumFrequency                = 51,
        GumPotency                  = 52,

        BotMopCleaning              = 70,

        VentilatorPower             = 80,
        VentilatorAutoBlow          = 81,

        TransferMachineSpeed        = 90,
        TransferMachineCapacity     = 91,
        CatapultThrowSpeed          = 92,

        IronSpeed                   = 100,
        IronQuality                 = 101,
        AutoIroning                 = 102,
        IronDuration                = 103,

        ConveyorBeltSpeed           = 110,
        PackagingSpeed              = 111,
        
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
        if (effectType == SkillEffectType.VentilatorPower ||
            effectType == SkillEffectType.VentilatorAutoBlow ||
            effectType == SkillEffectType.TransferMachineSpeed ||
            effectType == SkillEffectType.TransferMachineCapacity ||
            effectType == SkillEffectType.CatapultThrowSpeed)
        {
            if (FanManager.Instance == null || !FanManager.Instance.IsDryerRoomUnlocked)
                return false;
        }

        if (effectType == SkillEffectType.IronSpeed ||
            effectType == SkillEffectType.IronQuality ||
            effectType == SkillEffectType.AutoIroning ||
            effectType == SkillEffectType.IronDuration)
        {
            if (IronManager.Instance == null || !IronManager.Instance.IsRoomUnlocked)
                return false;
        }

        if (effectType == SkillEffectType.ConveyorBeltSpeed ||
            effectType == SkillEffectType.PackagingSpeed)
        {
            if (PackagingManager.Instance == null || !PackagingManager.Instance.IsUnlocked)
                return false;
        }

        if (effectType == SkillEffectType.TruckDeliverySpeed ||
            effectType == SkillEffectType.TruckPayoutQuality ||
            effectType == SkillEffectType.AutoGarageDoor)
        {
            if (CargoTruckManager.Instance == null || !CargoTruckManager.Instance.IsPurchased)
                return false;
        }

        if (IsLaundrySpecificSkill())
        {
            if (targetLaundry != null && !targetLaundry.isUnlocked)
                return false;
        }

        if (prerequisiteSkill != null)
        {
            if (SkillTreeGraphBuilder1.Instance == null || SkillTreeGraphBuilder1.Instance.GetLevel(prerequisiteSkill) <= 0)
                return false;
        }

        if (prerequisiteSkills != null && prerequisiteSkills.Count > 0)
        {
            if (SkillTreeGraphBuilder1.Instance == null) return false;

            for (int i = 0; i < prerequisiteSkills.Count; i++)
            {
                SkillData req = prerequisiteSkills[i];
                if (req != null && SkillTreeGraphBuilder1.Instance.GetLevel(req) <= 0)
                    return false;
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
               effectType == SkillEffectType.AutoGarageDoor       ||
               effectType == SkillEffectType.SecondMachine;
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
            return level; 
        }
        
        if (effectType == SkillEffectType.TruckPayoutQuality)
        {
            float[] payouts = new float[] { 1.00f, 1.15f, 1.30f, 1.45f, 1.60f };
            return payouts[Mathf.Clamp(level - 1, 0, payouts.Length - 1)];
        }

        if (effectType == SkillEffectType.DirtyLaundryFabricator) return level;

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
                 effectType == SkillEffectType.GoldenLaundryChance ||
                 effectType == SkillEffectType.VentilatorPower)
        {
            maxLevel = 10;
        }

        GetEconomyParameters(out int recBaseCost, out float growthMult);
        baseCost = recBaseCost;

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