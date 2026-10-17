#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(SkillTreeGraphBuilder1))]
public sealed class SkillTreeGraphBuilderEditor1 : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        SkillTreeGraphBuilder1 builder = (SkillTreeGraphBuilder1)target;
        EditorGUILayout.Space(8f);

        if (GUILayout.Button("Create / Refresh Connection Lines 1")) builder.RefreshConnectionVisuals1();
        if (GUILayout.Button("Reset Purchased Skill Levels 1") && EditorUtility.DisplayDialog(
                "Reset Skill Tree",
                "Skill level kayıtları ve kaydedilen skill etkileri silinecek. Para iade edilmeyecek. Devam edilsin mi?",
                "Reset Skills",
                "Cancel"))
            builder.ResetGraphData();

        EditorGUILayout.HelpBox(
            "Node'ları Scene'de elle oluşturup Skill Data alanını doldur. Parent node'un Connected Nodes listesine child node'ları ekle. Bu düğme çizgileri otomatik oluşturur/günceller; node'ları silmez veya taşımaz.",
            MessageType.Info);

        if (GUI.changed)
        {
            EditorUtility.SetDirty(builder);
            if (builder.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(builder.gameObject.scene);
        }
    }
}
#endif
