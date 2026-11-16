#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class QuestAssetGenerator
{
    private const string RootFolder = "Assets/ScriptableObjects/Quests";
    private const string TutorialFolder = RootFolder + "/Tutorial";
    private const string IntroFolder = RootFolder + "/Intro";
    private const string MidFolder = RootFolder + "/Mid";
    private const string EndFolder = RootFolder + "/EndGame";
    private const string InfiniteFolder = RootFolder + "/Infinite";

    [MenuItem("Tycoon/Generate All Quests (New 4-Phase System)")]
    public static void GenerateAllQuests()
    {
        EnsureFolderExists("Assets/ScriptableObjects");
        EnsureFolderExists(RootFolder);
        EnsureFolderExists(TutorialFolder);
        EnsureFolderExists(IntroFolder);
        EnsureFolderExists(MidFolder);
        EnsureFolderExists(EndFolder);
        EnsureFolderExists(InfiniteFolder);

        List<QuestData> createdTutorials = new List<QuestData>();
        List<QuestData> createdIntros = new List<QuestData>();
        List<QuestData> createdMids = new List<QuestData>();
        List<QuestData> createdEnds = new List<QuestData>();
        List<QuestData> createdInfinites = new List<QuestData>();

        // ==========================================
        // 1. TUTORIAL GÖREVLERİ (Sıralı 9 Görev - İşçi alma 1 kez)
        // ==========================================
        createdTutorials.Add(CreateOrUpdateQuest(TutorialFolder, "Tut_01_Collect", "tut_collect_1", "Collect 10 Dirty Laundries", QuestObjectiveType.CollectLaundryFromGround, 10, QuestPhase.Tutorial, 15, ""));
        createdTutorials.Add(CreateOrUpdateQuest(TutorialFolder, "Tut_02_Wash", "tut_wash_1", "Wash 5 Laundries", QuestObjectiveType.WashLaundries, 5, QuestPhase.Tutorial, 20, "ACH_FIRST_WASH"));
        createdTutorials.Add(CreateOrUpdateQuest(TutorialFolder, "Tut_03_Hire", "tut_hire_1", "Hire 1 Worker", QuestObjectiveType.HireWorker, 1, QuestPhase.Tutorial, 25, "ACH_FIRST_HIRE"));
        createdTutorials.Add(CreateOrUpdateQuest(TutorialFolder, "Tut_04_Basket", "tut_basket_1", "Upgrade Basket Capacity", QuestObjectiveType.UpgradeBasket, 1, QuestPhase.Tutorial, 30, ""));
        createdTutorials.Add(CreateOrUpdateQuest(TutorialFolder, "Tut_05_CleanFloor", "tut_clean_1", "Clean 3 Puddles", QuestObjectiveType.CleanFloor, 3, QuestPhase.Tutorial, 35, ""));
        createdTutorials.Add(CreateOrUpdateQuest(TutorialFolder, "Tut_06_Repair", "tut_repair_1", "Repair 1 Broken Machine", QuestObjectiveType.RepairMachine, 1, QuestPhase.Tutorial, 40, ""));
        createdTutorials.Add(CreateOrUpdateQuest(TutorialFolder, "Tut_07_Tree", "tut_tree_1", "Open Skill Tree", QuestObjectiveType.OpenSkillTree, 1, QuestPhase.Tutorial, 15, ""));
        createdTutorials.Add(CreateOrUpdateQuest(TutorialFolder, "Tut_08_SkillDirect", "tut_skill_dir", "Unlock Direct to Machine Skill", QuestObjectiveType.UnlockSpecificSkill, 1, QuestPhase.Tutorial, 50, "", SkillData.SkillEffectType.DirectToMachine));
        createdTutorials.Add(CreateOrUpdateQuest(TutorialFolder, "Tut_09_SkillAuto", "tut_skill_auto", "Unlock Auto Wash Skill", QuestObjectiveType.UnlockSpecificSkill, 1, QuestPhase.Tutorial, 60, "", SkillData.SkillEffectType.AutoWash));

        // ==========================================
        // 2. GİRİŞ FAZI (INTRO)
        // ==========================================
        createdIntros.Add(CreateOrUpdateQuest(IntroFolder, "Intro_01_Worker15", "int_work_15", "Hire 15 Workers", QuestObjectiveType.HireWorker, 15, QuestPhase.Intro, 50, ""));
        createdIntros.Add(CreateOrUpdateQuest(IntroFolder, "Intro_02_BuyBot", "int_bot_1", "Buy an Auto-Collector Bot", QuestObjectiveType.BuyAutoBot, 1, QuestPhase.Intro, 60, "ACH_BOT_OWNER"));
        createdIntros.Add(CreateOrUpdateQuest(IntroFolder, "Intro_03_HireGirl", "int_girl_1", "Hire 1 Girl Worker", QuestObjectiveType.HireGirl, 1, QuestPhase.Intro, 65, ""));
        createdIntros.Add(CreateOrUpdateQuest(IntroFolder, "Intro_04_HireBaby", "int_baby_1", "Hire 1 Baby Worker", QuestObjectiveType.HireBaby, 1, QuestPhase.Intro, 65, ""));
        createdIntros.Add(CreateOrUpdateQuest(IntroFolder, "Intro_05_HireTiger", "int_tiger_1", "Hire 1 Tiger", QuestObjectiveType.HireTiger, 1, QuestPhase.Intro, 70, ""));
        createdIntros.Add(CreateOrUpdateQuest(IntroFolder, "Intro_06_Skill1", "int_skill_1", "Upgrade 1 Skill in Skill Tree", QuestObjectiveType.UnlockAnySkillCount, 1, QuestPhase.Intro, 40, ""));
        createdIntros.Add(CreateOrUpdateQuest(IntroFolder, "Intro_07_Skill7", "int_skill_7", "Unlock 7 Skills in Total", QuestObjectiveType.UnlockAnySkillCount, 7, QuestPhase.Intro, 75, ""));
        createdIntros.Add(CreateOrUpdateQuest(IntroFolder, "Intro_08_SpendCash500", "int_spend_cash_500", "Spend $500 Cash", QuestObjectiveType.SpendCash, 500, QuestPhase.Intro, 60, ""));
        createdIntros.Add(CreateOrUpdateQuest(IntroFolder, "Intro_09_SpendDet20", "int_spend_det_20", "Spend 20 Detergent", QuestObjectiveType.SpendDetergent, 20, QuestPhase.Intro, 60, ""));

        // ==========================================
        // 3. ORTA FAZ (MID)
        // ==========================================
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_01_SecondMachine", "mid_mach_2", "Unlock Second Machine Slot", QuestObjectiveType.UnlockSpecificSkill, 1, QuestPhase.Mid, 80, "", SkillData.SkillEffectType.SecondMachine));
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_02_BuyMachine", "mid_buy_mach", "Purchase a New Machine", QuestObjectiveType.BuyMachine, 1, QuestPhase.Mid, 90, ""));
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_03_BuyThrower", "mid_thrower_1", "Buy a Laundry Thrower", QuestObjectiveType.BuyThrower, 1, QuestPhase.Mid, 95, ""));
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_04_Worker40", "mid_work_40", "Reach 40 Workers", QuestObjectiveType.HireWorker, 40, QuestPhase.Mid, 110, ""));
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_05_TransferMachine", "mid_trans_1", "Buy a Transfer Machine", QuestObjectiveType.BuyTransferMachine, 1, QuestPhase.Mid, 100, ""));
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_06_DryerRoom", "mid_dry_room", "Unlock Dryer Room", QuestObjectiveType.UnlockRoom, 1, QuestPhase.Mid, 120, "ACH_EXPANSION_1"));
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_07_Catapult", "mid_catapult_1", "Buy a Catapult", QuestObjectiveType.BuyCatapult, 1, QuestPhase.Mid, 100, ""));
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_08_Fan", "mid_fan_1", "Buy a Fan", QuestObjectiveType.BuyFan, 1, QuestPhase.Mid, 100, ""));
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_09_StartCombi", "mid_combi_1", "Turn On the Combi Boiler Once", QuestObjectiveType.StartCombi, 1, QuestPhase.Mid, 90, ""));
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_10_BuyAircraft", "mid_aircraft_1", "Buy 1 Aircraft", QuestObjectiveType.BuyAircraft, 1, QuestPhase.Mid, 130, ""));
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_11_Skill25", "mid_skill_25", "Unlock 25 Skills in Total", QuestObjectiveType.UnlockAnySkillCount, 25, QuestPhase.Mid, 150, "ACH_SKILL_MASTER"));
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_12_Skill40", "mid_skill_40", "Unlock 40 Skills in Total", QuestObjectiveType.UnlockAnySkillCount, 40, QuestPhase.Mid, 180, ""));
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_13_SpendCash5000", "mid_spend_cash_5k", "Spend $5,000 Cash", QuestObjectiveType.SpendCash, 5000, QuestPhase.Mid, 140, ""));
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_14_SpendDet150", "mid_spend_det_150", "Spend 150 Detergent", QuestObjectiveType.SpendDetergent, 150, QuestPhase.Mid, 140, ""));
        createdMids.Add(CreateOrUpdateQuest(MidFolder, "Mid_15_IronRoom", "mid_iron_room", "Unlock Ironing Room", QuestObjectiveType.UnlockRoom, 2, QuestPhase.Mid, 200, "ACH_EXPANSION_2"));

        // ==========================================
        // 4. SON FAZ (END GAME)
        // ==========================================
        createdEnds.Add(CreateOrUpdateQuest(EndFolder, "End_01_Iron", "end_iron_1", "Buy an Iron", QuestObjectiveType.BuyIron, 1, QuestPhase.EndGame, 150, ""));
        createdEnds.Add(CreateOrUpdateQuest(EndFolder, "End_02_Iron1", "end_iron_laundry_1", "Iron 1 Laundry", QuestObjectiveType.IronLaundries, 1, QuestPhase.EndGame, 160, ""));
        createdEnds.Add(CreateOrUpdateQuest(EndFolder, "End_03_AutoIronSkill", "end_skill_autoiron", "Unlock Auto Ironing Skill", QuestObjectiveType.UnlockSpecificSkill, 1, QuestPhase.EndGame, 250, "", SkillData.SkillEffectType.AutoIroning));
        createdEnds.Add(CreateOrUpdateQuest(EndFolder, "End_04_Iron100", "end_iron_laundry_100", "Iron 100 Laundries", QuestObjectiveType.IronLaundries, 100, QuestPhase.EndGame, 280, ""));
        createdEnds.Add(CreateOrUpdateQuest(EndFolder, "End_05_PackMachine", "end_pack_1", "Buy Packaging Machine", QuestObjectiveType.BuyPackagingMachine, 1, QuestPhase.EndGame, 300, "ACH_FACTORY_BOSS"));
        createdEnds.Add(CreateOrUpdateQuest(EndFolder, "End_06_Pack1", "end_pack_box_1", "Pack 1 Box", QuestObjectiveType.PackBoxes, 1, QuestPhase.EndGame, 310, ""));
        createdEnds.Add(CreateOrUpdateQuest(EndFolder, "End_07_Deliver1", "end_deliver_1", "Deliver 1 Package by Truck", QuestObjectiveType.DeliverPackages, 1, QuestPhase.EndGame, 330, ""));
        createdEnds.Add(CreateOrUpdateQuest(EndFolder, "End_08_Deliver10", "end_deliver_10", "Deliver 10 Packages", QuestObjectiveType.DeliverPackages, 10, QuestPhase.EndGame, 400, ""));
        createdEnds.Add(CreateOrUpdateQuest(EndFolder, "End_09_Deliver100", "end_deliver_100", "Deliver 100 Packages", QuestObjectiveType.DeliverPackages, 100, QuestPhase.EndGame, 600, ""));
        createdEnds.Add(CreateOrUpdateQuest(EndFolder, "End_10_Deliver500", "end_deliver_500", "Deliver 500 Packages", QuestObjectiveType.DeliverPackages, 500, QuestPhase.EndGame, 850, ""));
        createdEnds.Add(CreateOrUpdateQuest(EndFolder, "End_11_Deliver1000", "end_deliver_1000", "Deliver 1,000 Packages", QuestObjectiveType.DeliverPackages, 1000, QuestPhase.EndGame, 1200, ""));
        createdEnds.Add(CreateOrUpdateQuest(EndFolder, "End_12_SkillMax", "end_skill_max", "Unlock & Max All Skills", QuestObjectiveType.UnlockAnySkillCount, 50, QuestPhase.EndGame, 1500, "ACH_COMPLETIONIST"));

        // ==========================================
        // 5. SONSUZ DÖNGÜ (INFINITE)
        // ==========================================
        createdInfinites.Add(CreateOrUpdateQuest(InfiniteFolder, "Inf_01_Collect", "inf_collect", "Collect Dirty Laundries", QuestObjectiveType.CollectLaundryFromGround, 120, QuestPhase.EndGame, 90, ""));
        createdInfinites.Add(CreateOrUpdateQuest(InfiniteFolder, "Inf_02_Wash", "inf_wash", "Wash Laundries", QuestObjectiveType.WashLaundries, 100, QuestPhase.EndGame, 100, ""));
        createdInfinites.Add(CreateOrUpdateQuest(InfiniteFolder, "Inf_03_Earn", "inf_earn", "Earn Cash", QuestObjectiveType.EarnCash, 5000, QuestPhase.EndGame, 100, ""));
        createdInfinites.Add(CreateOrUpdateQuest(InfiniteFolder, "Inf_04_Deliver", "inf_deliver", "Deliver Packages", QuestObjectiveType.DeliverPackages, 25, QuestPhase.EndGame, 150, ""));

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        AssignToSceneQuestManager(createdTutorials, createdIntros, createdMids, createdEnds, createdInfinites);

        Debug.Log($"<color=green><b>[QUEST GENERATOR]</b></color> Yeni 4 Fazlı Sistem Görevleri Üretildi! Konum: <b>{RootFolder}</b>");
    }

    private static QuestData CreateOrUpdateQuest(
        string folder,
        string fileName,
        string id,
        string title,
        QuestObjectiveType type,
        int target,
        QuestPhase phase,
        int rewardWeight,
        string steamApiName,
        SkillData.SkillEffectType skillEffect = SkillData.SkillEffectType.MachineSpeed)
    {
        string assetPath = $"{folder}/{fileName}.asset";
        QuestData quest = AssetDatabase.LoadAssetAtPath<QuestData>(assetPath);

        if (quest == null)
        {
            quest = ScriptableObject.CreateInstance<QuestData>();
            AssetDatabase.CreateAsset(quest, assetPath);
        }

        quest.questID = id;
        quest.questTitle = title;
        quest.objectiveType = type;
        quest.targetAmount = target;
        quest.phase = phase;
        quest.baseRewardWeight = rewardWeight;
        quest.steamAchievementApiName = steamApiName;
        
        if (type == QuestObjectiveType.UnlockSpecificSkill)
        {
            quest.targetSkillEffect = skillEffect;
        }

        EditorUtility.SetDirty(quest);
        return quest;
    }

    private static void AssignToSceneQuestManager(
        List<QuestData> tutorials, 
        List<QuestData> intros, 
        List<QuestData> mids, 
        List<QuestData> ends, 
        List<QuestData> infinites)
    {
        QuestManager manager = Object.FindFirstObjectByType<QuestManager>();
        if (manager == null) return;

        SerializedObject so = new SerializedObject(manager);

        AssignListToProperty(so, "tutorialQuests", tutorials);
        AssignListToProperty(so, "introQuests", intros);
        AssignListToProperty(so, "midQuests", mids);
        AssignListToProperty(so, "endQuests", ends);
        AssignListToProperty(so, "infiniteRepeatQuests", infinites);

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(manager);
        Debug.Log("<color=cyan>[QUEST GENERATOR]</color> Sahnedeki QuestManager listeleri (5 Havuz) otomatik dolduruldu!");
    }

    private static void AssignListToProperty(SerializedObject so, string propertyName, List<QuestData> list)
    {
        SerializedProperty prop = so.FindProperty(propertyName);
        if (prop != null)
        {
            prop.ClearArray();
            for (int i = 0; i < list.Count; i++)
            {
                prop.InsertArrayElementAtIndex(i);
                prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            }
        }
    }

    private static void EnsureFolderExists(string folderPath)
    {
        if (AssetDatabase.IsValidFolder(folderPath)) return;

        string parent = Path.GetDirectoryName(folderPath)?.Replace("\\", "/");
        string newFolderName = Path.GetFileName(folderPath);
        if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(newFolderName))
        {
            AssetDatabase.CreateFolder(parent, newFolderName);
        }
    }
}
#endif