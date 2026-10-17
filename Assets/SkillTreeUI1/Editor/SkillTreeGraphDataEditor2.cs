#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(SkillTreeGraphData1))]
public sealed class SkillTreeGraphDataEditor1 : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        SkillTreeGraphData1 graph = (SkillTreeGraphData1)target;
        EditorGUILayout.Space(10f);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("Add All SkillData From Folder")) AddSkillsFromFolder(graph);
            if (GUILayout.Button("Generate Missing IDs")) GenerateMissingIds(graph);
        }
        if (GUILayout.Button("Validate Graph")) ValidateGraph(graph);
        EditorGUILayout.HelpBox("Her SkillData graph listesine bir kere eklenir. Entry içindeki Node Count alanı o skill'den kaç ayrı node üretileceğini belirler. Node'lar ve çizgiler otomatik oluşturulur.", MessageType.Info);
    }

    private static void AddSkillsFromFolder(SkillTreeGraphData1 graph)
    {
        string folder = string.IsNullOrWhiteSpace(graph.skillDataFolder) ? "Assets" : graph.skillDataFolder.Trim();
        if (!AssetDatabase.IsValidFolder(folder))
        {
            EditorUtility.DisplayDialog("Skill Tree Graph 1", $"Klasör bulunamadı: {folder}", "Tamam");
            return;
        }
        Undo.RecordObject(graph, "Add SkillData to Skill Tree Graph 1");
        string[] guids = AssetDatabase.FindAssets("t:SkillData", new[] { folder });
        int added = 0;
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            SkillData data = AssetDatabase.LoadAssetAtPath<SkillData>(path);
            if (data == null) continue;
            bool exists = false;
            foreach (SkillTreeGraphData1.Entry1 entry in graph.entries)
                if (entry != null && entry.skill == data) { exists = true; break; }
            if (exists) continue;
            graph.entries.Add(new SkillTreeGraphData1.Entry1 { skill = data });
            added++;
        }
        EditorUtility.SetDirty(graph);
        Debug.Log($"SkillTreeGraphDataEditor1: {added} yeni skill eklendi; toplam {graph.entries.Count}.", graph);
    }

    private static void GenerateMissingIds(SkillTreeGraphData1 graph)
    {
        Undo.RecordObject(graph, "Generate Skill IDs 1");
        int generated = 0;
        foreach (SkillTreeGraphData1.Entry1 entry in graph.entries)
        {
            if (entry == null || entry.skill == null || !string.IsNullOrWhiteSpace(entry.skill.skillID)) continue;
            Undo.RecordObject(entry.skill, "Generate Skill ID 1");
            entry.skill.skillID = Guid.NewGuid().ToString("N");
            EditorUtility.SetDirty(entry.skill);
            generated++;
        }
        AssetDatabase.SaveAssets();
        EditorUtility.SetDirty(graph);
        Debug.Log($"{generated} boş skillID oluşturuldu. Var olan ID'lere dokunulmadı.", graph);
    }

    private static void ValidateGraph(SkillTreeGraphData1 graph)
    {
        var errors = graph.Validate();
        if (errors.Count == 0)
        {
            int nodeCount = 0;
            foreach (SkillTreeGraphData1.Entry1 entry in graph.entries)
                if (entry != null && entry.skill != null) nodeCount += Mathf.Clamp(entry.nodeCount, 1, 100);
            EditorUtility.DisplayDialog("Skill Tree Graph 1", $"Graph geçerli. {graph.entries.Count} skill, toplam {nodeCount} node oluşturulacak.", "Tamam");
            return;
        }
        Debug.LogError("Skill Tree Graph 1 doğrulama hataları:\n- " + string.Join("\n- ", errors), graph);
        EditorUtility.DisplayDialog("Skill Tree Graph 1", string.Join("\n", errors), "Tamam");
    }
}
#endif
