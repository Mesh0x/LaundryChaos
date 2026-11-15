#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class QuestAssetGenerator
{
    private const string RootFolder = "Assets/ScriptableObjects/Quests";
    private const string TutorialFolder = RootFolder + "/Tutorial";
    private const string DynamicFolder = RootFolder + "/Dynamic";

    [MenuItem("Tycoon/Generate All Quests (5 Tutorial + 10 Dynamic)")]
    public static void GenerateAllQuests()
    {
        EnsureFolderExists("Assets/ScriptableObjects");
        EnsureFolderExists(RootFolder);
        EnsureFolderExists(TutorialFolder);
        EnsureFolderExists(DynamicFolder);

        List<QuestData> createdTutorials = new List<QuestData>();
        List<QuestData> createdDynamics = new List<QuestData>();

        // --- 5 BAŞLANGIÇ TUTORIAL GÖREVİ ---
        createdTutorials.Add(CreateOrUpdateQuest(
            folder: TutorialFolder,
            fileName: "Tut_01_CollectLaundries",
            id: "tut_wash_10",
            title: "Collect 10 Dirty Laundries",
            type: QuestObjectiveType.WashLaundries,
            target: 10,
            rewardWeight: 15,
            roomStage: 0,
            isTutorial: true,
            steamApiName: "ACH_FIRST_LOAD"
        ));

        createdTutorials.Add(CreateOrUpdateQuest(
            folder: TutorialFolder,
            fileName: "Tut_02_EarnCash",
            id: "tut_cash_150",
            title: "Earn $150 Cash",
            type: QuestObjectiveType.CollectCash,
            target: 150,
            rewardWeight: 20,
            roomStage: 0,
            isTutorial: true,
            steamApiName: ""
        ));

        createdTutorials.Add(CreateOrUpdateQuest(
            folder: TutorialFolder,
            fileName: "Tut_03_HireWorker",
            id: "tut_hire_1",
            title: "Hire 1 Worker",
            type: QuestObjectiveType.HireWorkers,
            target: 1,
            rewardWeight: 25,
            roomStage: 0,
            isTutorial: true,
            steamApiName: "ACH_FIRST_HIRE"
        ));

        createdTutorials.Add(CreateOrUpdateQuest(
            folder: TutorialFolder,
            fileName: "Tut_04_BuyMachine",
            id: "tut_machine_1",
            title: "Buy a Washing Machine",
            type: QuestObjectiveType.BuyMachines,
            target: 1,
            rewardWeight: 40,
            roomStage: 0,
            isTutorial: true,
            steamApiName: ""
        ));

        createdTutorials.Add(CreateOrUpdateQuest(
            folder: TutorialFolder,
            fileName: "Tut_05_UnlockFirstRoom",
            id: "tut_room_1",
            title: "Unlock a New Room",
            type: QuestObjectiveType.UnlockRoom,
            target: 1,
            rewardWeight: 60,
            roomStage: 0,
            isTutorial: true,
            steamApiName: "ACH_EXPANSION"
        ));

        // --- 10 DİNAMİK HAVUZ GÖREVİ (Oda Aşamalarına Göre Kademeli) ---
        createdDynamics.Add(CreateOrUpdateQuest(
            folder: DynamicFolder,
            fileName: "Dyn_01_Wash50",
            id: "dyn_wash_50",
            title: "Collect 50 Dirty Laundries",
            type: QuestObjectiveType.WashLaundries,
            target: 50,
            rewardWeight: 35,
            roomStage: 0,
            isTutorial: false,
            steamApiName: ""
        ));

        createdDynamics.Add(CreateOrUpdateQuest(
            folder: DynamicFolder,
            fileName: "Dyn_02_Cash2500",
            id: "dyn_cash_2500",
            title: "Earn $2,500 Cash",
            type: QuestObjectiveType.CollectCash,
            target: 2500,
            rewardWeight: 45,
            roomStage: 0,
            isTutorial: false,
            steamApiName: ""
        ));

        createdDynamics.Add(CreateOrUpdateQuest(
            folder: DynamicFolder,
            fileName: "Dyn_03_Hire2Workers",
            id: "dyn_hire_2",
            title: "Hire 2 Staff Members",
            type: QuestObjectiveType.HireWorkers,
            target: 2,
            rewardWeight: 55,
            roomStage: 0,
            isTutorial: false,
            steamApiName: ""
        ));

        createdDynamics.Add(CreateOrUpdateQuest(
            folder: DynamicFolder,
            fileName: "Dyn_04_BuyMachine",
            id: "dyn_machine_1",
            title: "Purchase 1 Machine",
            type: QuestObjectiveType.BuyMachines,
            target: 1,
            rewardWeight: 70,
            roomStage: 0,
            isTutorial: false,
            steamApiName: ""
        ));

        createdDynamics.Add(CreateOrUpdateQuest(
            folder: DynamicFolder,
            fileName: "Dyn_05_UnlockRoom",
            id: "dyn_room_1",
            title: "Unlock Another Room",
            type: QuestObjectiveType.UnlockRoom,
            target: 1,
            rewardWeight: 90,
            roomStage: 0,
            isTutorial: false,
            steamApiName: ""
        ));

        // Stage 1: Kurutma Odası Açıkken Gelenler
        createdDynamics.Add(CreateOrUpdateQuest(
            folder: DynamicFolder,
            fileName: "Dyn_06_Dry30Laundries",
            id: "dyn_dry_30",
            title: "Dry 30 Wet Laundries",
            type: QuestObjectiveType.DryLaundries,
            target: 30,
            rewardWeight: 60,
            roomStage: 1,
            isTutorial: false,
            steamApiName: "ACH_DRY_MASTER"
        ));

        createdDynamics.Add(CreateOrUpdateQuest(
            folder: DynamicFolder,
            fileName: "Dyn_07_Deliver25Clean",
            id: "dyn_clean_25",
            title: "Deliver 25 Clean Laundries",
            type: QuestObjectiveType.CleanLaundries,
            target: 25,
            rewardWeight: 65,
            roomStage: 1,
            isTutorial: false,
            steamApiName: ""
        ));

        // Stage 2: Ütü Odası Açıkken Gelenler
        createdDynamics.Add(CreateOrUpdateQuest(
            folder: DynamicFolder,
            fileName: "Dyn_08_Iron20Laundries",
            id: "dyn_iron_20",
            title: "Iron 20 Laundries",
            type: QuestObjectiveType.IronLaundries,
            target: 20,
            rewardWeight: 75,
            roomStage: 2,
            isTutorial: false,
            steamApiName: "ACH_IRON_PRO"
        ));

        // Stage 3: Paketleme Açıkken Gelenler
        createdDynamics.Add(CreateOrUpdateQuest(
            folder: DynamicFolder,
            fileName: "Dyn_09_Pack15Boxes",
            id: "dyn_pack_15",
            title: "Pack 15 Laundry Boxes",
            type: QuestObjectiveType.PackBoxes,
            target: 15,
            rewardWeight: 85,
            roomStage: 3,
            isTutorial: false,
            steamApiName: "ACH_BOX_PACKER"
        ));

        // Stage 4: Kargo Kamyonu Açıkken Gelenler
        createdDynamics.Add(CreateOrUpdateQuest(
            folder: DynamicFolder,
            fileName: "Dyn_10_Send5Trucks",
            id: "dyn_truck_5",
            title: "Dispatch 5 Cargo Trucks",
            type: QuestObjectiveType.SendTrucks,
            target: 5,
            rewardWeight: 110,
            roomStage: 4,
            isTutorial: false,
            steamApiName: "ACH_LOGISTICS_BOSS"
        ));

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        AssignToSceneQuestManager(createdTutorials, createdDynamics);

        Debug.Log($"<color=green><b>[QUEST GENERATOR]</b></color> 5 Tutorial ve 10 Dinamik görev başarıyla oluşturuldu! Konum: <b>{RootFolder}</b>");
    }

    private static QuestData CreateOrUpdateQuest(
        string folder,
        string fileName,
        string id,
        string title,
        QuestObjectiveType type,
        int target,
        int rewardWeight,
        int roomStage,
        bool isTutorial,
        string steamApiName)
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
        quest.baseRewardWeight = rewardWeight;
        quest.requiredRoomStage = roomStage;
        quest.isTutorialQuest = isTutorial;
        quest.steamAchievementApiName = steamApiName;

        EditorUtility.SetDirty(quest);
        return quest;
    }

    private static void AssignToSceneQuestManager(List<QuestData> tutorials, List<QuestData> dynamics)
    {
        QuestManager manager = Object.FindFirstObjectByType<QuestManager>();
        if (manager == null) return;

        SerializedObject so = new SerializedObject(manager);

        SerializedProperty tutProp = so.FindProperty("tutorialQuests");
        if (tutProp != null)
        {
            tutProp.ClearArray();
            for (int i = 0; i < tutorials.Count; i++)
            {
                tutProp.InsertArrayElementAtIndex(i);
                tutProp.GetArrayElementAtIndex(i).objectReferenceValue = tutorials[i];
            }
        }

        SerializedProperty dynProp = so.FindProperty("dynamicQuestPool");
        if (dynProp != null)
        {
            dynProp.ClearArray();
            for (int i = 0; i < dynamics.Count; i++)
            {
                dynProp.InsertArrayElementAtIndex(i);
                dynProp.GetArrayElementAtIndex(i).objectReferenceValue = dynamics[i];
            }
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(manager);
        Debug.Log("<color=cyan>[QUEST GENERATOR]</color> Sahnedeki QuestManager listeleri otomatik dolduruldu!");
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