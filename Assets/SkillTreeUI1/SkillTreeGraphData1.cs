using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Skill Tree/Graph Definition 1", fileName = "SkillTreeGraph1")]
public sealed class SkillTreeGraphData1 : ScriptableObject
{
    [Serializable]
    public sealed class Entry1
    {
        public SkillData skill;
        [Range(1, 100), Tooltip("Bu skill'den ağaçta kaç ayrı node oluşturulsun.")]
        public int nodeCount = 1;
        [Tooltip("Bu node'a giden ön koşul skill'leri. Boşsa başlangıç node'udur.")]
        public List<SkillData> prerequisites = new List<SkillData>();
        [Tooltip("Açık ise tüm ön koşullar, kapalı ise en az bir ön koşul açılmış olmalıdır.")]
        public bool requireAllPrerequisites = false;
        [Tooltip("Editor önizlemesinde node'u elle taşıdıysan Capture Positions ile kaydedilir.")]
        public bool useCustomPosition;
        public Vector2 editorPosition;
    }

    [Header("Skill listesi")]
    public List<Entry1> entries = new List<Entry1>();

    [Header("Otomatik ağaç yerleşimi")]
    [Min(40f)] public float horizontalSpacing = 260f;
    [Min(60f)] public float verticalSpacing = 280f;
    [Min(0f)] public float contentPadding = 180f;
    [Tooltip("Tek node'lu ardışık katmanları zikzak yerleştirir; düz bir dikey sıra oluşmasını azaltır.")]
    [Range(0f, 1f)] public float singleNodeLayerStagger = .4f;

    [Header("Editor asset taraması")]
    [Tooltip("SkillData asset'lerinin bulunduğu Assets altındaki klas. Örn: Assets/Data/Skills")]
    public string skillDataFolder = "Assets";

    public bool TryGetEntry(SkillData data, out Entry1 entry)
    {
        entry = null;
        if (data == null || entries == null) return false;
        foreach (Entry1 candidate in entries)
            if (candidate != null && candidate.skill == data) { entry = candidate; return true; }
        return false;
    }

    public List<string> Validate()
    {
        var errors = new List<string>();
        if (entries == null || entries.Count == 0) { errors.Add("Ağaçta henüz skill yok."); return errors; }
        var seenAssets = new HashSet<SkillData>();
        var seenIds = new Dictionary<string, SkillData>(StringComparer.Ordinal);
        foreach (Entry1 entry in entries)
        {
            if (entry == null) { errors.Add("Boş entry bulundu."); continue; }
            if (entry.skill == null) { errors.Add("Skill alanı boş olan entry var."); continue; }
            if (!seenAssets.Add(entry.skill)) errors.Add($"'{entry.skill.name}' aynı ağaçta birden fazla eklenmiş.");
            if (string.IsNullOrWhiteSpace(entry.skill.skillID)) errors.Add($"'{entry.skill.name}' için skillID boş.");
            else if (seenIds.TryGetValue(entry.skill.skillID, out SkillData other) && other != entry.skill)
                errors.Add($"Tekrarlanan skillID '{entry.skill.skillID}': {other.name} / {entry.skill.name}.");
            else seenIds[entry.skill.skillID] = entry.skill;
        }
        foreach (Entry1 entry in entries)
        {
            if (entry == null || entry.skill == null) continue;
            if (entry.prerequisites == null) { errors.Add($"'{entry.skill.name}' için prerequisites listesi null."); continue; }
            var uniquePrerequisites = new HashSet<SkillData>();
            foreach (SkillData prerequisite in entry.prerequisites)
            {
                if (prerequisite == null) errors.Add($"'{entry.skill.name}' içinde boş ön koşul var.");
                else if (!seenAssets.Contains(prerequisite)) errors.Add($"'{entry.skill.name}' ön koşulu '{prerequisite.name}' graph'ta yok.");
                else if (prerequisite == entry.skill) errors.Add($"'{entry.skill.name}' kendisini ön koşul göstermiş.");
                else if (!uniquePrerequisites.Add(prerequisite)) errors.Add($"'{entry.skill.name}' ön koşulu '{prerequisite.name}' tekrarlanmış.");
            }
        }
        if (errors.Count == 0 && HasCycle()) errors.Add("Ön koşul bağlantılarında döngü var.");
        return errors;
    }

    public bool HasCycle()
    {
        var state = new Dictionary<SkillData, byte>();
        foreach (Entry1 entry in entries)
            if (entry != null && entry.skill != null && Visit(entry.skill, state)) return true;
        return false;
    }

    private bool Visit(SkillData skill, Dictionary<SkillData, byte> state)
    {
        if (state.TryGetValue(skill, out byte value)) return value == 1;
        state[skill] = 1;
        TryGetEntry(skill, out Entry1 entry);
        if (entry != null && entry.prerequisites != null)
            foreach (SkillData prerequisite in entry.prerequisites)
                if (prerequisite != null && Visit(prerequisite, state)) return true;
        state[skill] = 2;
        return false;
    }
}
